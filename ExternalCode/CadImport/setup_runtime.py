"""Install the CAD worker's isolated dependencies; no system/robot environment changes."""
import argparse
import hashlib
import os
import shutil
import subprocess
import sys
import tempfile
import urllib.request
import zipfile
from pathlib import Path

from step_to_glb import runtime_platform


WINDOWS_ARCHIVES = (
    (
        "https://www.python.org/ftp/python/3.11.9/python-3.11.9-embed-amd64.zip",
        "009d6bf7e3b2ddca3d784fa09f90fe54336d5b60f0e0f305c37f400bf83cfd3b",
    ),
    (
        "https://files.pythonhosted.org/packages/ed/89/e24974c3c96bf157c41eb58a6a3d72b3c02b922d8fe63b8ab1565d55c296/"
        "cadquery_ocp-7.7.0-cp311-cp311-win_amd64.whl",
        "8d059724ff948debe47a4c962678363e193018a266a756d33c8dd3b3a8498da2",
    ),
)


def verified_archive(url, expected_digest, scratch, archive_dir):
    name = url.rsplit("/", 1)[-1]
    if archive_dir is None:
        archive = scratch / name
        print("下载 " + name, flush=True)
        with urllib.request.urlopen(url, timeout=60) as response, archive.open("wb") as output:
            shutil.copyfileobj(response, output)
    else:
        archive = archive_dir / name
    digest = hashlib.sha256()
    with archive.open("rb") as source:
        for block in iter(lambda: source.read(1024 * 1024), b""):
            digest.update(block)
    if digest.hexdigest() != expected_digest:
        raise ValueError("SHA-256 校验失败：" + str(archive))
    return archive


def prepare_windows_bundle(root, archive_dir):
    target = root / ".runtime" / "windows-x86_64" / "bundle"
    if target.exists():
        raise FileExistsError("Windows 转换包已存在：" + str(target))
    target.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=str(target.parent)) as temporary:
        scratch = Path(temporary)
        bundle = scratch / "bundle"
        python_archive, ocp_archive = (
            verified_archive(url, digest, scratch, archive_dir)
            for url, digest in WINDOWS_ARCHIVES
        )
        with zipfile.ZipFile(python_archive) as package:
            package.extractall(bundle)
        packages = bundle / "packages"
        with zipfile.ZipFile(ocp_archive) as package:
            package.extractall(packages)
        # Wheel installers spread .data/platlib into the installed package root.
        wheel_data = packages / "cadquery_ocp-7.7.0.data"
        shutil.copytree(wheel_data / "platlib", packages, dirs_exist_ok=True)
        shutil.rmtree(wheel_data)
        # Keep the embedded interpreter isolated. The relative path works after
        # the entire application folder is moved to a different machine.
        (bundle / "python311._pth").write_text("python311.zip\n.\npackages\n", encoding="ascii")
        bundle.rename(target)
    print("Windows STP 转换包已准备：" + str(target))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--wheel", type=Path, help="Optional local official cadquery-ocp 7.7.0 wheel for offline setup")
    mode.add_argument("--bundle-windows", action="store_true", help="Prepare the standalone Windows x64 build dependencies")
    parser.add_argument("--archive-dir", type=Path, help="Use local verified Windows archives instead of downloading")
    args = parser.parse_args()
    if args.bundle_windows:
        try:
            prepare_windows_bundle(Path(__file__).resolve().parent, args.archive_dir)
        except (OSError, ValueError, zipfile.BadZipFile) as error:
            parser.error(str(error))
        return
    if args.archive_dir is not None:
        parser.error("--archive-dir requires --bundle-windows")
    if not (3, 8) <= sys.version_info[:2] <= (3, 11):
        parser.error("请使用 64 位 Python 3.8～3.11 安装已验证的 cadquery-ocp 7.7.0")
    runtime = Path(__file__).resolve().parent / ".runtime" / runtime_platform()
    packages = runtime / "packages"
    packages.mkdir(parents=True, exist_ok=True)
    package = str(args.wheel.resolve()) if args.wheel else "cadquery-ocp==7.7.0"
    subprocess.run([sys.executable, "-m", "pip", "install", "--disable-pip-version-check",
                    "--only-binary=:all:", "--no-deps", "--upgrade", "--target", str(packages), package], check=True)
    environment = os.environ.copy()
    environment["PYTHONNOUSERSITE"] = "1"
    subprocess.run([sys.executable, "-c", "import sys; sys.path.insert(0, sys.argv[1]); from OCP.RWGltf import RWGltf_CafWriter", str(packages)],
                   check=True, env=environment)
    (runtime / "python-path.txt").write_text(sys.executable, encoding="utf-8")
    print("STP 转换组件已准备：" + str(runtime))


if __name__ == "__main__":
    main()
