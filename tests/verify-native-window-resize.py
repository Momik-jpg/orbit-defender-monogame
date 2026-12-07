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
    deadline = time.monotonic() + 25
    windows = ""
    while time.monotonic() < deadline:
        if process.poll() is not None:
            raise RuntimeError(f"Orbit Defender exited early: {process.returncode}")
        windows = subprocess.check_output(["xwininfo", "-root", "-tree"], text=True, timeout=4)
        candidates = []
        for line in windows.splitlines():
            match = re.match(r'^\s*(0x[\da-f]+)\s+.*?\s+(\d+)x(\d+)[+-]', line)
            if not match:
                continue
            native_id, width, height = match.groups()
            if TITLE not in line and (int(width), int(height)) != (WIDTH, HEIGHT):
                continue
            details = subprocess.check_output(["xwininfo", "-id", native_id], text=True, timeout=4)
            if "Map State: IsViewable" in details:
                candidates.append(native_id)
        # A dedicated Xvfb instance has no desktop applications. Selecting
        # an actual visible drawable also works if SDL uses a different X11 title.
        if len(candidates) == 1:
            return candidates[0]
        time.sleep(0.15)
    raise RuntimeError(f"No unique native Orbit Defender window appeared:\n{windows}")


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


def screenshot_state(path):
    with Image.open(path) as image:
        if image.size != (WIDTH, HEIGHT):
            return "unknown"
        rgb = image.convert("RGB")

        def has_ink(box, color, minimum):
            return sum(pixel == color for pixel in rgb.crop(box).getdata()) >= minimum

        if has_ink((450, 396, 830, 410), (170, 255, 220), 30):
            return "paused"
        if has_ink((20, 16, 480, 31), (255, 255, 255), 40):
            return "playing"
        return "unknown"


def check_focus_pause(x11, display, native_id, output_dir):
    window = int(native_id, 16)
    x11.XDefaultRootWindow.argtypes = [ctypes.c_void_p]
    x11.XDefaultRootWindow.restype = ctypes.c_ulong
    x11.XSetInputFocus.argtypes = [ctypes.c_void_p, ctypes.c_ulong, ctypes.c_int, ctypes.c_ulong]
    root = x11.XDefaultRootWindow(display)

    def focus(target):
        x11.XSetInputFocus(display, target, 2, 0)
        x11.XSync(display, 0)
        time.sleep(0.25)

    def enter(action):
        subprocess.run(["xdotool", action, "Return"], check=True, timeout=3)

    def press_enter():
        enter("keydown")
        time.sleep(0.1)
        enter("keyup")

    def wait_for_state(name, expected):
        path = output_dir / name
        for _ in range(16):
            subprocess.run(["import", "-window", native_id, str(path)], check=True, timeout=3)
            if screenshot_state(path) == expected:
                return
            time.sleep(0.1)
        raise RuntimeError(f"Expected {expected} in the native window, saw {screenshot_state(path)}")

    focus(window)
    press_enter()
    wait_for_state("05-play-before-focus.png", "playing")
    focus(root)
    enter("keydown")
    try:
        focus(window)
        wait_for_state("06-paused-after-focus.png", "paused")
    finally:
        enter("keyup")
    time.sleep(0.2)
    press_enter()
    wait_for_state("07-resumed-after-focus.png", "playing")
    print("Native focus loss paused the run; held Enter did not resume it; a fresh press did.", flush=True)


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
        check_focus_pause(x11, display, native_id, output_dir)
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
