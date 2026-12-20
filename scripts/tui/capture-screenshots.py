#!/usr/bin/env python3
"""Render `armada tui` screens to PNG for the README and the docs.

Runs the TUI in a pseudo-terminal of a fixed size (120x40 by default), emulates the terminal with pyte, and draws each
screen to a PNG with one font and one palette, so the shots look the same whoever retakes them. Each shot starts a fresh
TUI at a route, presses keys, waits for text, and saves the frame (PNG, plus the plain text next to it with --text).

  python3 scripts/tui/capture-screenshots.py --helm <Armada.Helm.dll> --server http://127.0.0.1:39410 \
      --token <session> --out assets [--only tui-1,tui-5] [--font /path/Mono.ttf] [--text DIR]

Needs pyte and Pillow (scripts/tui/capture-screenshots.sh makes a virtual environment with both). Use the wrapper:
it seeds the demo Admiral, starts it on ports of its own, signs in, runs this script, and stops the Admiral.
"""

import argparse
import fcntl
import json
import re
import urllib.request
import os
import pty
import select
import signal
import struct
import sys
import tempfile
import termios
import time

import pyte
from PIL import Image, ImageDraw, ImageFont

# One dark palette for every shot: the 16 ANSI colors as a dark terminal theme shows them.
BACKGROUND = (30, 32, 38)
FOREGROUND = (222, 224, 228)
ANSI = {
    "black": (30, 32, 38), "red": (232, 98, 98), "green": (98, 200, 128), "brown": (230, 180, 70),
    "yellow": (230, 180, 70), "blue": (74, 163, 223), "magenta": (196, 130, 220), "cyan": (86, 190, 200),
    "white": (200, 203, 210),
    "brightblack": (128, 132, 142), "brightred": (255, 120, 120), "brightgreen": (120, 222, 150),
    "brightbrown": (245, 200, 90), "brightyellow": (245, 200, 90), "brightblue": (110, 185, 240),
    "brightmagenta": (215, 155, 235), "brightcyan": (120, 210, 220), "brightwhite": (245, 246, 248),
}
FONT_CANDIDATES = [
    ("/System/Library/Fonts/Menlo.ttc", 0, 1),
    ("/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf", None, None),
    ("/usr/share/fonts/TTF/DejaVuSansMono.ttf", None, None),
]

# Each shot: output name, route, steps. A step is ["wait", text], ["keys", text], ["sleep", seconds] or
# ["waitgone", text]. Keys use Python escapes ("\r" Enter, "\t" Tab, "\x1b[B" Down).
SHOTS = [
    {"name": "screenshot-tui-1", "title": "A conversation with an executive",
     "route": "/conversations/{conversations:Partial refunds}", "prefs": {"SidebarVisible": False},
     "steps": [["wait", "CONVERSATIONS"], ["wait", "Both are in Needs You"], ["sleep", 2.0]]},
    {"name": "screenshot-tui-2", "title": "Needs You", "route": "/inbox",
     "steps": [["wait", "Support Analyst"], ["sleep", 2.0]]},
    {"name": "screenshot-tui-3", "title": "The org chart", "route": "/organization",
     "steps": [["wait", "Direct reports"], ["sleep", 2.0]]},
    {"name": "screenshot-tui-4", "title": "Insights", "route": "/insights",
     "steps": [["wait", "How much of my attention"], ["sleep", 2.0]]},
    {"name": "screenshot-tui-5", "title": "Employees", "route": "/organization?tab=employees",
     "prefs": {"SidebarVisible": False, "Tables": {"EmployeesScreen": {
         "VisibleColumns": ["name", "title", "status", "duties", "manager", "description"], "PageSize": 50}}},
     "steps": [["wait", "Engineering Director"], ["sleep", 2.0]]},
    {"name": "screenshot-tui-6", "title": "A lineage", "route": "/lineages/{lineages:Specify partial refunds}",
     "steps": [["wait", "What reviewers found"], ["sleep", 2.0]]},
    {"name": "screenshot-tui-7", "title": "A standing order", "route": "/standing-orders/{standing-orders:Weekly brief}",
     "steps": [["wait", "What it asks for"], ["sleep", 2.0]]},
    {"name": "screenshot-tui-8", "title": "An executive asks for approval",
     "route": "/conversations/{conversations:Questions about partial refunds}", "prefs": {"SidebarVisible": False},
     "steps": [["wait", "CONVERSATIONS"], ["wait", "waiting for approval"], ["sleep", 2.0]]},
]


class Terminal:
    """The TUI in a pseudo-terminal, emulated by pyte."""

    def __init__(self, argv, env, cols, rows):
        self.screen = pyte.Screen(cols, rows)
        self.stream = pyte.ByteStream(self.screen)
        self.pid, self.fd = pty.fork()
        if self.pid == 0:
            os.execvpe(argv[0], argv, env)
        fcntl.ioctl(self.fd, termios.TIOCSWINSZ, struct.pack("HHHH", rows, cols, 0, 0))

    def pump(self, seconds):
        end = time.time() + seconds
        while True:
            remaining = end - time.time()
            ready, _, _ = select.select([self.fd], [], [], max(0.0, remaining))
            if ready:
                try:
                    data = os.read(self.fd, 65536)
                except OSError:
                    data = b""
                if not data:
                    return
                self.stream.feed(data)
            if time.time() >= end:
                return

    def text(self):
        return "\n".join(self.screen.display)

    def wait(self, predicate, seconds):
        end = time.time() + seconds
        while time.time() < end:
            self.pump(0.1)
            if predicate(self.text()):
                return True
        return predicate(self.text())

    def send(self, data):
        os.write(self.fd, data.encode("utf-8"))
        self.pump(0.2)

    def close(self):
        try:
            os.write(self.fd, b"\x11")  # Ctrl+Q
            self.pump(1.0)
        except OSError:
            pass
        try:
            os.kill(self.pid, signal.SIGKILL)
        except ProcessLookupError:
            pass
        try:
            os.waitpid(self.pid, 0)
        except ChildProcessError:
            pass
        try:
            os.close(self.fd)
        except OSError:
            pass


def load_fonts(path, size):
    if path:
        return ImageFont.truetype(path, size), ImageFont.truetype(path, size)
    for file, regular, bold in FONT_CANDIDATES:
        if os.path.exists(file):
            if regular is None:
                return ImageFont.truetype(file, size), ImageFont.truetype(file, size)
            return ImageFont.truetype(file, size, index=regular), ImageFont.truetype(file, size, index=bold)
    sys.exit("No monospace font found: pass --font")


def color(value, default, bold):
    if value == "default":
        return default
    if value in ANSI:
        if bold and not value.startswith("bright") and ("bright" + value) in ANSI and default is FOREGROUND:
            return ANSI[value]
        return ANSI[value]
    if len(value) == 6:
        try:
            return tuple(int(value[i:i + 2], 16) for i in (0, 2, 4))
        except ValueError:
            return default
    return default


def render(screen, path, font_path, size):
    regular, bold = load_fonts(font_path, size)
    cell_w = int(round(regular.getlength("M")))
    cell_h = int(round(size * 1.18))
    pad = cell_w * 2
    width = screen.columns * cell_w + pad * 2
    height = screen.lines * cell_h + pad * 2
    image = Image.new("RGB", (width, height), BACKGROUND)
    draw = ImageDraw.Draw(image)
    ascent = regular.getmetrics()[0]
    baseline = (cell_h - (ascent + regular.getmetrics()[1])) // 2
    for y in range(screen.lines):
        row = screen.buffer[y]
        for x in range(screen.columns):
            ch = row[x]
            fg = color(ch.fg, FOREGROUND, ch.bold)
            bg = color(ch.bg, BACKGROUND, False)
            if ch.reverse:
                fg, bg = bg, fg
            left = pad + x * cell_w
            top = pad + y * cell_h
            if bg != BACKGROUND:
                draw.rectangle([left, top, left + cell_w - 1, top + cell_h - 1], fill=bg)
            if ch.data and ch.data != " ":
                if not draw_box(draw, ch.data, left, top, cell_w, cell_h, fg):
                    draw.text((left, top + baseline), ch.data, font=bold if ch.bold else regular, fill=fg)
            if ch.underscore:
                draw.line([left, top + cell_h - 3, left + cell_w - 1, top + cell_h - 3], fill=fg, width=2)
    # 64 colors keep the antialiased text smooth at a third of the size of a full-color PNG.
    image.quantize(colors=64, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).save(path, optimize=True)


def draw_box(draw, ch, left, top, w, h, fg):
    """Box-drawing characters as lines that join across cells, whatever the font."""
    light = {"\u2500": "lr", "\u2502": "ud", "\u250c": "rd", "\u2510": "ld", "\u2514": "ru", "\u2518": "lu",
             "\u251c": "udr", "\u2524": "udl", "\u252c": "lrd", "\u2534": "lru", "\u253c": "udlr",
             "\u256d": "rd", "\u256e": "ld", "\u2570": "ru", "\u256f": "lu"}
    heavy = {"\u2501": "lr", "\u2503": "ud", "\u250f": "rd", "\u2513": "ld", "\u2517": "ru", "\u251b": "lu",
             "\u2523": "udr", "\u252b": "udl", "\u2533": "lrd", "\u253b": "lru", "\u254b": "udlr"}
    double = {"\u2550": "lr", "\u2551": "ud", "\u2554": "rd", "\u2557": "ld", "\u255a": "ru", "\u255d": "lu"}
    if ch in light:
        parts, width = light[ch], 2
    elif ch in heavy:
        parts, width = heavy[ch], 4
    elif ch in double:
        parts, width = double[ch], 4
    else:
        return False
    cx, cy = left + w // 2, top + h // 2
    if "l" in parts:
        draw.line([left, cy, cx, cy], fill=fg, width=width)
    if "r" in parts:
        draw.line([cx, cy, left + w, cy], fill=fg, width=width)
    if "u" in parts:
        draw.line([cx, top, cx, cy], fill=fg, width=width)
    if "d" in parts:
        draw.line([cx, cy, cx, top + h], fill=fg, width=width)
    return True


def resolve(args, route):
    """Replace {kind:Name} in a route with the id of the object of that kind whose Name or Title is Name."""
    def lookup(match):
        kind, name = match.group(1), match.group(2)
        request = urllib.request.Request(args.server.rstrip("/") + "/api/v1/" + kind + "/enumerate",
                                         data=json.dumps({"MaxResults": 1000}).encode("utf-8"), method="POST",
                                         headers={"Content-Type": "application/json", "Authorization": "Bearer " + args.token})
        with urllib.request.urlopen(request, timeout=30) as response:
            objects = json.load(response).get("Objects") or []
        for item in objects:
            definition = item.get("Definition") if isinstance(item.get("Definition"), dict) else {}
            if name in (item.get("Name"), item.get("Title"), definition.get("Name"), definition.get("Title")):
                return item["Id"]
        raise SystemExit("No %s named '%s' on %s" % (kind, name, args.server))
    return re.sub(r"\{([a-z-]+):([^}]+)\}", lookup, route)


def run_shot(args, shot, work):
    prefs = os.path.join(work, shot["name"] + "-tui.json")
    with open(prefs, "w") as f:
        prefs_json = {"SchemaVersion": 1, "Theme": "Dark", "Glyphs": "Unicode"}
        prefs_json.update(shot.get("prefs", {}))
        json.dump(prefs_json, f)
    env = {k: v for k, v in os.environ.items() if not k.startswith("ARMADA_") and k not in ("NO_COLOR", "COLORFGBG", "TERM_PROGRAM")}
    env.update({
        "TERM": "xterm-256color", "COLORTERM": "truecolor", "LANG": "en_US.UTF-8", "LC_ALL": "en_US.UTF-8", "TZ": "UTC",
        "ARMADA_DATA_DIR": os.path.join(work, "data"), "ARMADA_TUI_PREFERENCES": prefs,
        "ARMADA_TUI_CREDENTIAL_STORE": "file", "ARMADA_TUI_CREDENTIALS": os.path.join(work, "credentials.json"),
        "ARMADA_TOKEN": args.token, "DOTNET_NOLOGO": "1",
    })
    argv = ["dotnet", args.helm, "tui", "--server", args.server, "--route", resolve(args, shot["route"])]
    term = Terminal(argv, env, args.cols, args.rows)
    ok = True
    try:
        term.wait(lambda t: "Armada" in t and "F10" in t, 40)
        for step in shot["steps"]:
            kind, value = step[0], step[1]
            if kind == "wait":
                if not term.wait(lambda t, v=value: v in t, 25):
                    print("[capture] %s: '%s' never appeared" % (shot["name"], value), file=sys.stderr)
                    ok = False
            elif kind == "waitgone":
                term.wait(lambda t, v=value: v not in t, 25)
            elif kind == "keys":
                term.send(value)
            elif kind == "sleep":
                term.pump(float(value))
        render(term.screen, os.path.join(args.out, shot["name"] + ".png"), args.font, args.font_size)
        if args.text:
            with open(os.path.join(args.text, shot["name"] + ".txt"), "w") as f:
                f.write("\n".join(line.rstrip() for line in term.screen.display) + "\n")
    finally:
        term.close()
    return ok


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--helm", required=True, help="Path to Armada.Helm.dll")
    p.add_argument("--server", required=True, help="Admiral URL")
    p.add_argument("--token", required=True, help="Session or personal token")
    p.add_argument("--out", required=True, help="Folder for the PNGs")
    p.add_argument("--text", help="Folder for the plain-text frames (optional)")
    p.add_argument("--only", help="Comma-separated shot names")
    p.add_argument("--cols", type=int, default=120)
    p.add_argument("--rows", type=int, default=40)
    p.add_argument("--font", help="A monospace TrueType font (default: Menlo, else DejaVu Sans Mono)")
    p.add_argument("--font-size", type=int, default=32)
    p.add_argument("--list", action="store_true", help="List the shots and exit")
    args = p.parse_args()
    if args.list:
        for shot in SHOTS:
            print("%-20s %-30s %s" % (shot["name"], shot["route"], shot["title"]))
        return 0
    os.makedirs(args.out, exist_ok=True)
    if args.text:
        os.makedirs(args.text, exist_ok=True)
    only = set(args.only.split(",")) if args.only else None
    failed = []
    with tempfile.TemporaryDirectory(prefix="armada-tui-shots-") as work:
        for shot in SHOTS:
            if only and shot["name"] not in only:
                continue
            print("[capture] %s (%s)" % (shot["name"], shot["route"]))
            if not run_shot(args, shot, work):
                failed.append(shot["name"])
    if failed:
        print("[capture] incomplete: " + ", ".join(failed), file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
