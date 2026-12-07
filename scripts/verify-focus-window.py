"""Drive real X11 focus and keyboard events while observing the production game loop."""
import ctypes as c
import re
import subprocess
import threading
import time

x = c.CDLL("libX11.so.6")
xt = c.CDLL("libXtst.so.6")


def bind(lib, name, args, result=c.c_int):
    f = getattr(lib, name)
    f.argtypes, f.restype = args, result
    return f


D, W = c.c_void_p, c.c_ulong
display = bind(x, "XOpenDisplay", [c.c_char_p], D)(None)
assert display, "No native X11 display"
root = bind(x, "XDefaultRootWindow", [D], W)(display)
create = bind(x, "XCreateSimpleWindow", [D, W, c.c_int, c.c_int, c.c_uint, c.c_uint,
                                       c.c_uint, W, W], W)
map_window = bind(x, "XMapRaised", [D, W])
focus = bind(x, "XSetInputFocus", [D, W, c.c_int, W])
sync = bind(x, "XSync", [D, c.c_int])
query_keys = bind(x, "XQueryKeymap", [D, c.POINTER(c.c_ubyte)])
keycode = bind(x, "XKeysymToKeycode", [D, W], c.c_ubyte)(display, 0xff0d)
fake_key = bind(xt, "XTestFakeKeyEvent", [D, c.c_uint, c.c_int, W])


def enter(down):
    assert fake_key(display, keycode, int(down), 0), "Could not send real X11 Enter event"
    sync(display, 0)
    keys = (c.c_ubyte * 32)()
    query_keys(display, keys)
    assert bool(keys[keycode // 8] & (1 << (keycode % 8))) == down, "Enter state did not reach X11"


def move_focus(window):
    # Without a window manager the SDL window may still be unmapped.
    map_window(display, window)
    sync(display, 0)

    def is_viewable():
        result = subprocess.check_output(["xwininfo", "-id", hex(window), "-stats"],
                                         text=True, timeout=5)
        return "Map State: IsViewable" in result

    wait(is_viewable, f"Window {hex(window)} was not viewable")
    focus(display, window, 1, 0)
    sync(display, 0)


def window_id():
    output = subprocess.check_output(["xwininfo", "-root", "-tree"], text=True, timeout=5)
    match = re.search(r'(0x[0-9a-fA-F]+)\s+"Orbit Focus Window QA"', output)
    return int(match[1], 16) if match else None


def wait(read, msg, seconds=10):
    deadline = time.monotonic() + seconds
    while time.monotonic() < deadline:
        if state := read():
            return state
        time.sleep(0.05)
    raise AssertionError(msg)


def main():
    command = ["dotnet", "tests/OrbitDefender.FocusWindow/bin/Release/net8.0/OrbitDefender.FocusWindow.dll"]
    game = subprocess.Popen(command, stdout=subprocess.PIPE, text=True)
    states = []

    def read_states():
        for line in game.stdout:
            print(line, end="", flush=True)
            if line.startswith("FOCUS "):
                states.append(line.strip())

    reader = threading.Thread(target=read_states, daemon=True)
    reader.start()
    try:
        def latest(active, mode):
            return states and states[-1] == f"FOCUS {active} {mode}"

        try:
            window = wait(window_id, "Native MonoGame window did not open")
        except AssertionError:
            print(subprocess.check_output(["xwininfo", "-root", "-tree"], text=True), flush=True)
            raise
        other = create(display, root, 1260, 740, 130, 115, 0, 0, 0)
        map_window(display, other)
        sync(display, 0)
        move_focus(window)
        wait(lambda:latest(True, "Menu"), "The real window did not activate its menu")

        enter(True)
        wait(lambda:latest(True, "Playing"), "Fresh Enter did not start the real game")
        enter(False)

        move_focus(other)
        wait(lambda:latest(False, "Paused"), "Losing native focus did not pause the game")
        print("A native window focus change paused the game.", flush=True)

        at_loss = len(states)
        enter(True)
        move_focus(window)
        wait(lambda:latest(True, "Paused"), "Game did not stay paused when focus returned")
        time.sleep(0.45)
        assert "FOCUS True Playing" not in states[at_loss:], "Holding Enter across focus resumed the game"
        enter(False)
        time.sleep(0.2)
        assert latest(True, "Paused"), "Releasing Enter resumed the game"
        assert "FOCUS True Playing" not in states[at_loss:], "The game briefly resumed without a fresh Enter"
        enter(True)
        wait(lambda:latest(True, "Playing"), "Fresh Enter did not resume the real game")
        enter(False)
        print("Holding Enter across focus did not resume; a fresh Enter did.", flush=True)
    finally:
        enter(False)
        game.terminate()
        try:
            game.wait(timeout=5)
        except subprocess.TimeoutExpired:
            game.kill()


if __name__ == "__main__":
    main()
