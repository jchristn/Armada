#!/usr/bin/env python3
"""Measure WebSocket fan-out and the Insights rollup on a running, seeded Admiral (docs/PERFORMANCE.md).

Usage: perf-live.py <base-url> <bearer-token> [--sockets 10,100,500] [--events 20] [--no-rollup]

Fan-out: opens the sockets, creates one objective at a time over REST, and measures from the time the Admiral wrote into the
objective.changed event to the time each socket had read it. All sockets live in this one process, so its own reading is
part of the number. It waits for three quiet seconds first: a seeded Admiral tells its conversations about finished work in its
first fifteen seconds, hundreds of events a second, and a socket with 64 unread frames is closed by design. Every socket must
receive every event.

Rollup: waits for the Admiral's first pass, a minute after its start, then rolls up all 30 days and the present day again.
It writes objectives and rollups: use a throwaway data directory only.
"""
import argparse
import asyncio
import base64
import datetime
import json
import os
import struct
import sys
import time
import urllib.request
from urllib.parse import urlparse


def percentile(values, pct):
    ordered = sorted(values)
    return ordered[min(len(ordered) - 1, int(round((len(ordered) - 1) * pct / 100.0)))] if ordered else 0.0


def call(base, token, method, path, body=None):
    request = urllib.request.Request(base + path, method=method, data=None if body is None else json.dumps(body).encode(),
                                     headers={"Authorization": "Bearer " + token, "Content-Type": "application/json"})
    with urllib.request.urlopen(request, timeout=300) as response:
        return json.loads(response.read())


async def connect(url, token):
    reader, writer = await asyncio.open_connection(url.hostname, url.port)
    key = base64.b64encode(os.urandom(16)).decode()
    writer.write(("GET /ws HTTP/1.1\r\nHost: %s:%d\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Key: %s\r\n"
                  "Sec-WebSocket-Version: 13\r\nAuthorization: Bearer %s\r\n\r\n" % (url.hostname, url.port, key, token)).encode())
    await writer.drain()
    head = await reader.readuntil(b"\r\n\r\n")
    if b" 101 " not in head.split(b"\r\n")[0]:
        raise RuntimeError("upgrade refused: " + head.split(b"\r\n")[0].decode())
    return reader, writer


async def listen(reader, frames, heard):
    try:
        while True:
            first, length = struct.unpack("!BB", await reader.readexactly(2))
            length &= 0x7F
            if length == 126:
                length = struct.unpack("!H", await reader.readexactly(2))[0]
            elif length == 127:
                length = struct.unpack("!Q", await reader.readexactly(8))[0]
            payload = await reader.readexactly(length)
            heard[0] = time.time()
            if first & 0x0F == 1 and b'"objective.changed"' in payload[:200]:
                frames.append((time.time(), payload))
            if first & 0x0F == 8:
                return
    except (asyncio.IncompleteReadError, ConnectionError):
        return


def written(frame):
    text = json.loads(frame)["timestamp"].rstrip("Z")
    whole, _, part = text.partition(".")
    return datetime.datetime.fromisoformat(whole + "+00:00").timestamp() + float("0." + (part or "0"))


async def fan_out(base, token, sockets, events):
    url = urlparse(base)
    connections = [await connect(url, token) for _ in range(sockets)]
    received = [[] for _ in range(sockets)]
    heard = [time.time()]
    tasks = [asyncio.create_task(listen(c[0], received[i], heard)) for i, c in enumerate(connections)]
    waited = time.time() + 60
    while time.time() - heard[0] < 3 and time.time() < waited:
        await asyncio.sleep(0.2)
    for number in range(events):
        await asyncio.to_thread(call, base, token, "POST", "/api/v1/objectives", {"Title": "Fan-out %d of %d" % (number, sockets)})
        deadline = time.time() + 10
        while time.time() < deadline and any(len(r) <= number for r in received):
            await asyncio.sleep(0.02)
    each, last = [], []
    for number in range(events):
        delays = [(r[number][0] - written(r[number][1])) * 1000 for r in received if len(r) > number]
        each += delays
        last.append(max(delays) if delays else 0.0)
    got = sum(min(len(r), events) for r in received)
    size = len(received[0][0][1]) if received[0] else 0
    for task in tasks:
        task.cancel()
    for _, writer in connections:
        writer.close()
    print("| %d | %d of %d | %.1f | %.1f | %.1f | %.1f | %d |" % (sockets, got, sockets * events, percentile(each, 50), percentile(each, 95), percentile(last, 50), max(last), size))
    return got == sockets * events


def rollup(base, token):
    status = {}
    for _ in range(120):
        status = call(base, token, "GET", "/api/v1/insights/status")
        if status.get("LastPassMs") is not None:
            break
        time.sleep(1)
    print("first pass: %s ms, healthy %s" % (status.get("LastPassMs"), status.get("Healthy")))
    today = datetime.datetime.now(datetime.timezone.utc).date()
    for days in (30, 1):
        timings = []
        result = {}
        for _ in range(3):
            start = time.perf_counter()
            result = call(base, token, "POST", "/api/v1/insights/rollup", {"From": str(today - datetime.timedelta(days=days - 1)), "To": str(today)})
            timings.append((time.perf_counter() - start) * 1000)
        print("%d day(s) again: median of 3 %.0f ms, longest %.0f ms, %s" % (days, percentile(timings, 50), max(timings), json.dumps(result)[:200]))


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("base")
    parser.add_argument("token")
    parser.add_argument("--sockets", default="10,100,500")
    parser.add_argument("--events", type=int, default=20)
    parser.add_argument("--no-rollup", action="store_true")
    args = parser.parse_args()
    print("load %.1f" % os.getloadavg()[0])
    print("| Sockets | Delivered | One socket p50 (ms) | p95 | Last socket p50 | longest | Bytes |")
    print("|---:|---:|---:|---:|---:|---:|---:|")
    complete = True
    for sockets in args.sockets.split(","):
        complete = asyncio.run(fan_out(args.base, args.token, int(sockets), args.events)) and complete
    if not args.no_rollup:
        rollup(args.base, args.token)
    return 0 if complete else 1


if __name__ == "__main__":
    sys.exit(main())
