"""Check a real SDL window in Xvfb, with fictional local score data."""

import ctypes
from pathlib import Path
import hashlib
import json
import os
import re
import subprocess
import sys
import tempfile
import time

from PIL import Image

TITLE = "Orbit Defender - Andrin Portfolio"
WIDTH, HEIGHT = 1280, 720
SIZES = ((1280, 720), (640, 360), (480, 640), (1280, 720))


def window_id(process):
    for _ in range(80):
        if process.poll() is not None:
            raise RuntimeError(f"Orbit Defender exited early: {process.returncode}")
        windows = subprocess.check_output(["xwininfo", "-root", "-tree"], text=True, timeout=4)
        match = re.search(r'(0x[0-9a-f]+) "' + re.escape(TITLE) + r'"', windows)
        if match:
            return match.group(1)
        time.sleep(0.1)
    raise RuntimeError("A native Orbit Defender window did not appear")


def check_rows(path, width, height):
    with Image.open(path) as image:
        if image.size != (width, height):
            return False
        rgb = image.convert("RGB")
        scale = min(1, width / WIDTH, height / HEIGHT)
        top = int((height - HEIGHT * scale) / 2)

        def has_ink(y, ink):
            start = top + int(y * scale)
            band = rgb.crop((0, start, width, start + max(2, round(14 * scale))))
            return ink in band.getdata()

        return has_ink(264, (200, 211, 224)) and all(
            has_ink(420 + 22 * row, (214, 223, 236)) for row in range(10)
        )


def check_window(process, output_dir):
    native_id = window_id(process)
    x11 = ctypes.CDLL("libX11.so.6")
    x11.XOpenDisplay.argtypes = [ctypes.c_char_p]
    x11.XOpenDisplay.restype = ctypes.c_void_p
    x11.XResizeWindow.argtypes = [ctypes.c_void_p, ctypes.c_ulong, ctypes.c_uint, ctypes.c_uint]
    x11.XSync.argtypes = [ctypes.c_void_p, ctypes.c_int]
    x11.XCloseDisplay.argtypes = [ctypes.c_void_p]
    display = x11.XOpenDisplay(None)
    if not display:
        raise RuntimeError("The isolated X11 display is unavailable")
    try:
        for index, (width, height) in enumerate(SIZES):
            if index:
                x11.XResizeWindow(display, int(native_id, 16), width, height)
                x11.XSync(display, 0)
            path = output_dir / f"{index + 1:02d}-{width}x{height}.png"
            for _ in range(20):
                time.sleep(0.15)
                try:
                    subprocess.run(["import", "-window", native_id, str(path)], check=True, timeout=3)
                except subprocess.CalledProcessError:
                    if process.poll() is not None:
                        raise
                    continue
                if check_rows(path, width, height):
                    print(f"Native window {width}x{height}: controls and all 10 scores visible.", flush=True)
                    break
            else:
                raise RuntimeError(f"Controls or high scores missing in the actual {width}x{height} window")
    finally:
        x11.XCloseDisplay(display)


def main():
    output_dir = Path(os.environ["ORBIT_WINDOW_PREVIEW_DIR"])
    output_dir.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="orbit-window-") as temporary:
        data = Path(temporary)
        fixture = data / "AndrinPortfolio" / "OrbitDefender" / "highscores.json"
        fixture.parent.mkdir(parents=True)
        fixture.write_text(json.dumps([
            {"PlayerName": f"Fiktiver Pilot {row}", "Score": (11 - row) * 100,
             "Level": 11 - row, "CreatedAtUtc": "2026-01-01T00:00:00Z"}
            for row in range(1, 11)
        ]), encoding="utf-8")
        original = hashlib.sha256(fixture.read_bytes()).hexdigest()
        process = subprocess.Popen(
            ["dotnet", str(Path(sys.argv[1]).resolve())],
            env={**os.environ, "XDG_DATA_HOME": str(data)},
        )
        try:
            check_window(process, output_dir)
        finally:
            process.terminate()
            try:
                process.wait(timeout=5)
            except subprocess.TimeoutExpired:
                process.kill()
                process.wait(timeout=5)
        if hashlib.sha256(fixture.read_bytes()).hexdigest() != original:
            raise RuntimeError("The menu changed the fictional score file")


if __name__ == "__main__":
    main()
