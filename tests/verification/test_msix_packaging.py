"""Verification tests for R-030 MSIX manifest template, assets, and scripts/package-msix.ps1."""
import io
import json
from pathlib import Path
import re
import shutil
import struct
import subprocess
import sys
import tempfile
import unittest
import xml.etree.ElementTree as ET
import zipfile

if sys.platform == "win32":
    import winreg
else:
    winreg = None

ROOT = Path(__file__).resolve().parents[2]
MSIX_DIR = ROOT / "installer" / "msix"
ASSETS_DIR = MSIX_DIR / "Assets"
MANIFEST_TEMPLATE_PATH = MSIX_DIR / "AppxManifest.template.xml"
STORE_IDENTITY_PATH = MSIX_DIR / "store-identity.json"
PACKAGE_SCRIPT_PATH = ROOT / "scripts" / "package-msix.ps1"
DEV_INSTALL_SCRIPT_PATH = ROOT / "scripts" / "msix-dev-install.ps1"
DIRECTORY_BUILD_PROPS_PATH = ROOT / "Directory.Build.props"
PACKAGED_REGISTRAR_PATH = ROOT / "src" / "AIMonitor.Infrastructure" / "Windows" / "PackagedStartupRegistrar.cs"

NS_DEFAULT = "http://schemas.microsoft.com/appx/manifest/foundation/windows10"
NS_UAP = "http://schemas.microsoft.com/appx/manifest/uap/windows10"
NS_UAP5 = "http://schemas.microsoft.com/appx/manifest/uap/windows10/5"
NS_RESCAP = "http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities"
NS_DESKTOP6 = "http://schemas.microsoft.com/appx/manifest/desktop/windows10/6"

EXPECTED_STORE_IDENTITY = {
    "IdentityName": "PenguinStudio.AIMonitor",
    "Publisher": "CN=62D389B7-9B90-47C0-93E0-D15854DD8EED",
    "PublisherDisplayName": "Penguin Studio",
}

EXPECTED_ASSETS = {
    "StoreLogo.png": (50, 50),
    "Square44x44Logo.png": (44, 44),
    "Square44x44Logo.targetsize-16_altform-unplated.png": (16, 16),
    "Square44x44Logo.targetsize-24_altform-unplated.png": (24, 24),
    "Square44x44Logo.targetsize-32_altform-unplated.png": (32, 32),
    "Square44x44Logo.targetsize-48_altform-unplated.png": (48, 48),
    "Square44x44Logo.targetsize-256_altform-unplated.png": (256, 256),
    "Square150x150Logo.png": (150, 150),
    "Wide310x150Logo.png": (310, 150),
    "Square310x310Logo.png": (310, 310),
}

PNG_SIGNATURE = b"\x89PNG\r\n\x1a\n"
SDK_ROOTS_KEY = r"SOFTWARE\WOW6432Node\Microsoft\Windows Kits\Installed Roots"


def read_png_dimensions(path: Path) -> tuple[int, int]:
    """Read width and height directly from the PNG IHDR chunk without third-party packages."""
    data = path.read_bytes()
    if len(data) < 24 or data[:8] != PNG_SIGNATURE:
        raise ValueError(f"{path} is not a valid PNG file")
    chunk_length, chunk_type = struct.unpack(">I4s", data[8:16])
    if chunk_type != b"IHDR" or chunk_length < 13:
        raise ValueError(f"{path} does not start with a valid IHDR chunk")
    return struct.unpack(">II", data[16:24])


def read_version_prefix() -> str:
    tree = ET.parse(DIRECTORY_BUILD_PROPS_PATH)
    node = tree.find(".//VersionPrefix")
    if node is None or not node.text:
        raise AssertionError("VersionPrefix missing from Directory.Build.props")
    return node.text.strip()


def render_manifest(identity: dict[str, str], version_four_part: str) -> str:
    template = MANIFEST_TEMPLATE_PATH.read_text(encoding="utf-8")
    return (
        template
        .replace("$IdentityName$", identity["IdentityName"])
        .replace("$Publisher$", identity["Publisher"])
        .replace("$PublisherDisplayName$", identity["PublisherDisplayName"])
        .replace("$Version$", version_four_part)
    )


def find_windows_sdk_tools() -> tuple[Path, Path] | None:
    """Locate makeappx.exe and makepri.exe under KitsRoot10 from the Windows registry."""
    if winreg is None:
        return None
    try:
        with winreg.OpenKey(winreg.HKEY_LOCAL_MACHINE, SDK_ROOTS_KEY) as key:
            kits_root, _ = winreg.QueryValueEx(key, "KitsRoot10")
    except OSError:
        return None

    bin_dir = Path(kits_root) / "bin"
    if not bin_dir.is_dir():
        return None

    version_dirs = []
    for entry in bin_dir.iterdir():
        if not entry.is_dir() or not re.fullmatch(r"\d+(?:\.\d+)+", entry.name):
            continue
        version_dirs.append((tuple(int(part) for part in entry.name.split(".")), entry))

    for _, version_dir in sorted(version_dirs, reverse=True):
        makeappx = version_dir / "x64" / "makeappx.exe"
        makepri = version_dir / "x64" / "makepri.exe"
        if makeappx.is_file() and makepri.is_file():
            return makeappx, makepri
    return None


class MsixManifestAndAssetsTests(unittest.TestCase):
    def test_store_identity_has_partner_center_values_and_no_placeholders(self):
        self.assertTrue(STORE_IDENTITY_PATH.is_file(), f"Missing {STORE_IDENTITY_PATH}")
        data = json.loads(STORE_IDENTITY_PATH.read_text(encoding="utf-8"))
        self.assertEqual(EXPECTED_STORE_IDENTITY, data)
        for key, value in data.items():
            self.assertNotIn("PLACEHOLDER", value.upper(), f"{key} still contains placeholder")

    def test_manifest_template_renders_valid_xml_with_exact_schema_and_startup_task(self):
        self.assertTrue(MANIFEST_TEMPLATE_PATH.is_file(), f"Missing {MANIFEST_TEMPLATE_PATH}")
        template = MANIFEST_TEMPLATE_PATH.read_text(encoding="utf-8")
        for token in ("$IdentityName$", "$Publisher$", "$PublisherDisplayName$", "$Version$"):
            self.assertIn(token, template)

        identity = json.loads(STORE_IDENTITY_PATH.read_text(encoding="utf-8"))
        version_prefix = read_version_prefix()
        expected_version = f"{version_prefix}.0"
        rendered = render_manifest(identity, expected_version)

        self.assertIsNone(re.search(r"\$[A-Za-z0-9_]+\$", rendered), "Unreplaced token in rendered manifest")

        namespaces = {}
        for _, (prefix, uri) in ET.iterparse(io.StringIO(rendered), events=["start-ns"]):
            namespaces[prefix] = uri
        self.assertEqual(
            {
                "": NS_DEFAULT,
                "uap": NS_UAP,
                "uap5": NS_UAP5,
                "rescap": NS_RESCAP,
                "desktop6": NS_DESKTOP6,
            },
            namespaces,
        )

        root = ET.fromstring(rendered)
        self.assertEqual(f"{{{NS_DEFAULT}}}Package", root.tag)
        self.assertEqual(
            {"uap", "uap5", "rescap", "desktop6"},
            set(root.attrib.get("IgnorableNamespaces", "").split()),
        )

        identity_el = root.find(f"{{{NS_DEFAULT}}}Identity")
        self.assertIsNotNone(identity_el)
        self.assertEqual(identity["IdentityName"], identity_el.attrib.get("Name"))
        self.assertEqual(identity["Publisher"], identity_el.attrib.get("Publisher"))
        self.assertEqual(expected_version, identity_el.attrib.get("Version"))
        self.assertRegex(identity_el.attrib.get("Version", ""), r"^\d+\.\d+\.\d+\.0$")
        self.assertEqual("x64", identity_el.attrib.get("ProcessorArchitecture"))

        props_el = root.find(f"{{{NS_DEFAULT}}}Properties")
        self.assertIsNotNone(props_el)
        self.assertEqual("AIMonitor", props_el.findtext(f"{{{NS_DEFAULT}}}DisplayName"))
        self.assertEqual(identity["PublisherDisplayName"], props_el.findtext(f"{{{NS_DEFAULT}}}PublisherDisplayName"))
        logo_rel = props_el.findtext(f"{{{NS_DEFAULT}}}Logo")
        self.assertEqual(r"Assets\StoreLogo.png", logo_rel)
        self.assertEqual(
            "disabled",
            props_el.findtext(f"{{{NS_DESKTOP6}}}FileSystemWriteVirtualization"),
        )
        self.assertEqual(
            "disabled",
            props_el.findtext(f"{{{NS_DESKTOP6}}}RegistryWriteVirtualization"),
        )

        tdf_el = root.find(f"{{{NS_DEFAULT}}}Dependencies/{{{NS_DEFAULT}}}TargetDeviceFamily")
        self.assertIsNotNone(tdf_el)
        self.assertEqual("Windows.Desktop", tdf_el.attrib.get("Name"))
        self.assertEqual("10.0.17763.0", tdf_el.attrib.get("MinVersion"))
        self.assertEqual("10.0.26100.0", tdf_el.attrib.get("MaxVersionTested"))

        res_el = root.find(f"{{{NS_DEFAULT}}}Resources/{{{NS_DEFAULT}}}Resource")
        self.assertIsNotNone(res_el)
        self.assertEqual("en-us", res_el.attrib.get("Language"))

        app_el = root.find(f"{{{NS_DEFAULT}}}Applications/{{{NS_DEFAULT}}}Application")
        self.assertIsNotNone(app_el)
        self.assertEqual("AIMonitor", app_el.attrib.get("Id"))
        self.assertEqual("AIUsageMonitor.exe", app_el.attrib.get("Executable"))
        self.assertEqual("Windows.FullTrustApplication", app_el.attrib.get("EntryPoint"))

        visual_el = app_el.find(f"{{{NS_UAP}}}VisualElements")
        self.assertIsNotNone(visual_el)
        self.assertEqual("AIMonitor", visual_el.attrib.get("DisplayName"))
        self.assertEqual("AI usage and quota monitor", visual_el.attrib.get("Description"))
        self.assertEqual("transparent", visual_el.attrib.get("BackgroundColor"))
        sq150_rel = visual_el.attrib.get("Square150x150Logo")
        sq44_rel = visual_el.attrib.get("Square44x44Logo")
        self.assertEqual(r"Assets\Square150x150Logo.png", sq150_rel)
        self.assertEqual(r"Assets\Square44x44Logo.png", sq44_rel)

        tile_el = visual_el.find(f"{{{NS_UAP}}}DefaultTile")
        self.assertIsNotNone(tile_el)
        wide_rel = tile_el.attrib.get("Wide310x150Logo")
        sq310_rel = tile_el.attrib.get("Square310x310Logo")
        self.assertEqual(r"Assets\Wide310x150Logo.png", wide_rel)
        self.assertEqual(r"Assets\Square310x310Logo.png", sq310_rel)

        # Every referenced asset in the manifest must exist on disk.
        for rel in (logo_rel, sq150_rel, sq44_rel, wide_rel, sq310_rel):
            asset_path = MSIX_DIR / rel.replace("\\", "/")
            self.assertTrue(asset_path.is_file(), f"Referenced manifest asset missing: {asset_path}")

        ext_el = app_el.find(f"{{{NS_DEFAULT}}}Extensions/{{{NS_UAP5}}}Extension")
        self.assertIsNotNone(ext_el)
        self.assertEqual("windows.startupTask", ext_el.attrib.get("Category"))
        startup_el = ext_el.find(f"{{{NS_UAP5}}}StartupTask")
        self.assertIsNotNone(startup_el)
        self.assertEqual("false", startup_el.attrib.get("Enabled"))
        self.assertEqual("AIMonitor", startup_el.attrib.get("DisplayName"))

        # StartupTask TaskId must match PackagedStartupRegistrar.StartupTaskId in code.
        self.assertTrue(PACKAGED_REGISTRAR_PATH.is_file(), f"Missing {PACKAGED_REGISTRAR_PATH}")
        registrar_src = PACKAGED_REGISTRAR_PATH.read_text(encoding="utf-8")
        match = re.search(r'\bStartupTaskId\s*=\s*"([^"]+)"', registrar_src)
        self.assertIsNotNone(match, "StartupTaskId constant not found in PackagedStartupRegistrar.cs")
        self.assertEqual(match.group(1), startup_el.attrib.get("TaskId"))
        self.assertEqual("AIMonitorStartup", startup_el.attrib.get("TaskId"))

        cap_els = root.findall(f"{{{NS_DEFAULT}}}Capabilities/{{{NS_RESCAP}}}Capability")
        cap_names = {el.attrib.get("Name") for el in cap_els}
        self.assertIn("runFullTrust", cap_names)
        self.assertIn("unvirtualizedResources", cap_names)

    def test_msix_assets_exist_with_exact_pixel_sizes(self):
        for filename, expected_size in EXPECTED_ASSETS.items():
            asset_path = ASSETS_DIR / filename
            self.assertTrue(asset_path.is_file(), f"Missing MSIX asset: {asset_path}")
            self.assertEqual(expected_size, read_png_dimensions(asset_path), f"Wrong PNG dimensions for {filename}")


@unittest.skipIf(shutil.which("pwsh") is None, "pwsh not found")
class PackageMsixScriptTests(unittest.TestCase):
    def _create_synthetic_publish_dir(self, parent: Path) -> tuple[Path, bytes]:
        pub_dir = parent / "publish"
        pub_dir.mkdir(parents=True)
        exe_bytes = b"MZ-synthetic-aimonitor-executable"
        (pub_dir / "AIUsageMonitor.exe").write_bytes(exe_bytes)
        (pub_dir / "README.md").write_text("# Synthetic README\n", encoding="utf-8")
        (pub_dir / "LICENSE").write_text("Synthetic GPL-3.0 text\n", encoding="utf-8")
        (pub_dir / "THIRD-PARTY-NOTICES.md").write_text("Synthetic notices\n", encoding="utf-8")
        return pub_dir, exe_bytes

    def _write_identity(self, parent: Path, identity: dict[str, str] | None = None) -> Path:
        payload = identity or {
            "IdentityName": "Example.TestAIMonitor",
            "Publisher": "CN=11111111-2222-3333-4444-555555555555",
            "PublisherDisplayName": "Example Studio",
        }
        identity_path = parent / "identity.json"
        identity_path.write_text(json.dumps(payload), encoding="utf-8")
        return identity_path

    def _run_package_script(
        self,
        pub_dir: Path,
        stage_dir: Path,
        out_dir: Path,
        identity_path: Path,
        version: str,
        stage_only: bool,
    ) -> subprocess.CompletedProcess[str]:
        self.assertTrue(PACKAGE_SCRIPT_PATH.is_file(), f"Missing {PACKAGE_SCRIPT_PATH}")
        cmd = [
            "pwsh",
            "-NoProfile",
            "-NonInteractive",
            "-File",
            str(PACKAGE_SCRIPT_PATH),
            "-PublishDir",
            str(pub_dir),
            "-StageDir",
            str(stage_dir),
            "-OutputDir",
            str(out_dir),
            "-IdentityPath",
            str(identity_path),
            "-Version",
            version,
        ]
        if stage_only:
            cmd.append("-StageOnly")
        return subprocess.run(cmd, capture_output=True, text=True, cwd=ROOT)

    def test_stage_only_rejects_placeholder_identity(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            pub_dir, _ = self._create_synthetic_publish_dir(root)
            stage_dir = root / "stage"
            out_dir = root / "out"
            identity_path = root / "identity.json"
            identity_path.write_text(
                json.dumps({
                    "IdentityName": "PenguinStudio.PLACEHOLDER",
                    "Publisher": "CN=00000000-0000-0000-0000-000000000000",
                    "PublisherDisplayName": "Example Studio",
                }),
                encoding="utf-8",
            )

            result = self._run_package_script(pub_dir, stage_dir, out_dir, identity_path, "2.1.0", stage_only=True)

            self.assertNotEqual(0, result.returncode)
            combined = (result.stdout + "\n" + result.stderr).lower()
            self.assertIn("placeholder", combined)
            if out_dir.exists():
                self.assertEqual([], list(out_dir.glob("*.msix*")))

    def test_stage_only_writes_manifest_assets_exe_and_docs_and_stops_before_packing(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            pub_dir, exe_bytes = self._create_synthetic_publish_dir(root)
            stage_dir = root / "stage"
            out_dir = root / "out"
            identity = {
                "IdentityName": "Example.TestAIMonitor",
                "Publisher": "CN=11111111-2222-3333-4444-555555555555",
                "PublisherDisplayName": "Example Studio",
            }
            identity_path = root / "identity.json"
            identity_path.write_text(json.dumps(identity), encoding="utf-8")

            result = self._run_package_script(pub_dir, stage_dir, out_dir, identity_path, "2.1.0", stage_only=True)

            self.assertEqual(0, result.returncode, f"stdout:\n{result.stdout}\nstderr:\n{result.stderr}")
            self.assertEqual(exe_bytes, (stage_dir / "AIUsageMonitor.exe").read_bytes())
            self.assertTrue((stage_dir / "LICENSE.txt").is_file())
            self.assertTrue((stage_dir / "README.md").is_file())
            self.assertTrue((stage_dir / "THIRD-PARTY-NOTICES.md").is_file())

            for filename, expected_size in EXPECTED_ASSETS.items():
                staged_asset = stage_dir / "Assets" / filename
                self.assertTrue(staged_asset.is_file(), f"Missing staged asset: {staged_asset}")
                self.assertEqual(expected_size, read_png_dimensions(staged_asset))

            manifest_path = stage_dir / "AppxManifest.xml"
            self.assertTrue(manifest_path.is_file())
            manifest_text = manifest_path.read_text(encoding="utf-8")
            self.assertIsNone(re.search(r"\$[A-Za-z0-9_]+\$", manifest_text))
            manifest_root = ET.fromstring(manifest_text)
            identity_el = manifest_root.find(f"{{{NS_DEFAULT}}}Identity")
            self.assertIsNotNone(identity_el)
            self.assertEqual(identity["IdentityName"], identity_el.attrib.get("Name"))
            self.assertEqual(identity["Publisher"], identity_el.attrib.get("Publisher"))
            self.assertEqual("2.1.0.0", identity_el.attrib.get("Version"))
            self.assertEqual(
                identity["PublisherDisplayName"],
                manifest_root.findtext(f"{{{NS_DEFAULT}}}Properties/{{{NS_DEFAULT}}}PublisherDisplayName"),
            )

            self.assertFalse((stage_dir / "resources.pri").exists())
            if out_dir.exists():
                self.assertEqual([], list(out_dir.glob("*.msix*")))

    def test_full_run_produces_pri_msix_and_msixupload_via_kitsroot10(self):
        tools = find_windows_sdk_tools()
        if tools is None:
            self.skipTest("makeappx.exe / makepri.exe not found via registry KitsRoot10")

        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            pub_dir, _ = self._create_synthetic_publish_dir(root)
            stage_dir = root / "stage"
            out_dir = root / "out"
            identity_path = root / "identity.json"
            identity_path.write_text(
                json.dumps({
                    "IdentityName": "Example.TestAIMonitor",
                    "Publisher": "CN=11111111-2222-3333-4444-555555555555",
                    "PublisherDisplayName": "Example Studio",
                }),
                encoding="utf-8",
            )

            result = self._run_package_script(pub_dir, stage_dir, out_dir, identity_path, "2.1.0", stage_only=False)

            self.assertEqual(0, result.returncode, f"stdout:\n{result.stdout}\nstderr:\n{result.stderr}")
            self.assertTrue((stage_dir / "resources.pri").is_file())

            msix_path = out_dir / "AIMonitor_2.1.0_x64.msix"
            msixupload_path = out_dir / "AIMonitor_2.1.0_x64.msixupload"
            self.assertTrue(msix_path.is_file())
            self.assertGreater(msix_path.stat().st_size, 0)
            self.assertTrue(msixupload_path.is_file())

            with zipfile.ZipFile(msix_path, "r") as msix_zip:
                msix_entries = set(msix_zip.namelist())
                for required_entry in (
                    "AppxManifest.xml",
                    "AIUsageMonitor.exe",
                    "resources.pri",
                    "LICENSE.txt",
                    "Assets/StoreLogo.png",
                ):
                    self.assertIn(required_entry, msix_entries)

            with zipfile.ZipFile(msixupload_path, "r") as upload_zip:
                self.assertEqual([msix_path.name], upload_zip.namelist())

    def test_stage_only_refuses_non_empty_stage_without_marker_and_keeps_files(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            pub_dir, _ = self._create_synthetic_publish_dir(root)
            stage_dir = root / "stage"
            stage_dir.mkdir()
            kept_file = stage_dir / "keep-me.txt"
            kept_file.write_text("user content", encoding="utf-8")
            kept_nested = stage_dir / "nested"
            kept_nested.mkdir()
            (kept_nested / "data.bin").write_bytes(b"\x01\x02\x03")
            out_dir = root / "out"
            identity_path = self._write_identity(root)

            result = self._run_package_script(pub_dir, stage_dir, out_dir, identity_path, "2.1.0", stage_only=True)

            self.assertNotEqual(0, result.returncode)
            self.assertTrue(kept_file.is_file())
            self.assertEqual("user content", kept_file.read_text(encoding="utf-8"))
            self.assertEqual(b"\x01\x02\x03", (kept_nested / "data.bin").read_bytes())
            self.assertFalse((stage_dir / "AppxManifest.xml").exists())

    def test_stage_only_refuses_stage_dir_equal_to_or_inside_publish_dir_and_keeps_publish_files(self):
        cases = (
            ("equal_to_publish", lambda pub: pub),
            ("inside_publish", lambda pub: pub / "nested-stage"),
        )
        for case, choose_stage in cases:
            with self.subTest(case=case):
                with tempfile.TemporaryDirectory() as tmp:
                    root = Path(tmp)
                    pub_dir, exe_bytes = self._create_synthetic_publish_dir(root)
                    stage_dir = choose_stage(pub_dir)
                    out_dir = root / "out"
                    identity_path = self._write_identity(root)

                    result = self._run_package_script(
                        pub_dir, stage_dir, out_dir, identity_path, "2.1.0", stage_only=True
                    )

                    self.assertNotEqual(0, result.returncode)
                    self.assertEqual(exe_bytes, (pub_dir / "AIUsageMonitor.exe").read_bytes())
                    self.assertTrue((pub_dir / "README.md").is_file())
                    self.assertTrue((pub_dir / "LICENSE").is_file())
                    self.assertTrue((pub_dir / "THIRD-PARTY-NOTICES.md").is_file())

    def test_stage_only_cleans_and_reuses_stage_with_marker(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            pub_dir, exe_bytes = self._create_synthetic_publish_dir(root)
            stage_dir = root / "stage"
            stage_dir.mkdir()
            (stage_dir / ".msix-stage").write_text("", encoding="utf-8")
            stale_file = stage_dir / "stale.txt"
            stale_file.write_text("stale", encoding="utf-8")
            stale_dir = stage_dir / "stale-dir"
            stale_dir.mkdir()
            (stale_dir / "old.bin").write_bytes(b"old")
            out_dir = root / "out"
            identity_path = self._write_identity(root)

            result = self._run_package_script(pub_dir, stage_dir, out_dir, identity_path, "2.1.0", stage_only=True)

            self.assertEqual(0, result.returncode, f"stdout:\n{result.stdout}\nstderr:\n{result.stderr}")
            self.assertFalse(stale_file.exists())
            self.assertFalse(stale_dir.exists())
            self.assertEqual(exe_bytes, (stage_dir / "AIUsageMonitor.exe").read_bytes())
            self.assertTrue((stage_dir / "AppxManifest.xml").is_file())

    def test_stage_only_placeholder_check_is_case_sensitive_exact_uppercase(self):
        cases = (
            (
                "todo",
                {
                    "IdentityName": "Example.todo",
                    "Publisher": "CN=11111111-2222-3333-4444-555555555555",
                    "PublisherDisplayName": "todo",
                },
            ),
            (
                "lowercase_placeholder",
                {
                    "IdentityName": "Example.placeholder",
                    "Publisher": "CN=placeholder",
                    "PublisherDisplayName": "placeholder",
                },
            ),
        )
        for case, identity in cases:
            with self.subTest(case=case):
                with tempfile.TemporaryDirectory() as tmp:
                    root = Path(tmp)
                    pub_dir, _ = self._create_synthetic_publish_dir(root)
                    stage_dir = root / "stage"
                    out_dir = root / "out"
                    identity_path = self._write_identity(root, identity)

                    result = self._run_package_script(
                        pub_dir, stage_dir, out_dir, identity_path, "2.1.0", stage_only=True
                    )

                    self.assertEqual(0, result.returncode, f"stdout:\n{result.stdout}\nstderr:\n{result.stderr}")
                    manifest_path = stage_dir / "AppxManifest.xml"
                    self.assertTrue(manifest_path.is_file())
                    manifest_root = ET.fromstring(manifest_path.read_text(encoding="utf-8"))
                    identity_el = manifest_root.find(f"{{{NS_DEFAULT}}}Identity")
                    self.assertIsNotNone(identity_el)
                    self.assertEqual(identity["IdentityName"], identity_el.attrib.get("Name"))

    def test_full_run_resources_pri_does_not_mention_msix_stage_marker(self):
        has_tools = find_windows_sdk_tools() is not None or (
            shutil.which("makeappx.exe") is not None and shutil.which("makepri.exe") is not None
        )
        if not has_tools:
            self.skipTest("makeappx.exe / makepri.exe not found via KitsRoot10 or PATH")

        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            pub_dir, _ = self._create_synthetic_publish_dir(root)
            stage_dir = root / "stage"
            out_dir = root / "out"
            identity_path = self._write_identity(root)

            result = self._run_package_script(pub_dir, stage_dir, out_dir, identity_path, "2.1.0", stage_only=False)

            self.assertEqual(0, result.returncode, f"stdout:\n{result.stdout}\nstderr:\n{result.stderr}")
            pri_path = stage_dir / "resources.pri"
            self.assertTrue(pri_path.is_file())
            pri_bytes = pri_path.read_bytes()
            self.assertNotIn(b".msix-stage", pri_bytes)
            self.assertNotIn(".msix-stage".encode("utf-16-le"), pri_bytes)
            self.assertNotIn(".msix-stage".encode("utf-16-be"), pri_bytes)

            with zipfile.ZipFile(out_dir / "AIMonitor_2.1.0_x64.msix", "r") as msix_zip:
                self.assertNotIn(".msix-stage", msix_zip.namelist())


class MsixDevInstallScriptTests(unittest.TestCase):
    def test_remove_filters_on_is_development_mode(self):
        self.assertTrue(DEV_INSTALL_SCRIPT_PATH.is_file(), f"Missing {DEV_INSTALL_SCRIPT_PATH}")
        script_text = DEV_INSTALL_SCRIPT_PATH.read_text(encoding="utf-8")
        # Strip single-line PowerShell comments so only executable code counts.
        code_only = re.sub(r"(?m)#.*$", "", script_text)
        self.assertRegex(code_only, r"\$Remove\b")
        self.assertRegex(
            code_only,
            r"Get-AppxPackage[\s\S]*\bIsDevelopmentMode\b[\s\S]*Remove-AppxPackage",
        )


if __name__ == "__main__":
    unittest.main()
