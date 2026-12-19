"""A relay in front of an A2A agent: it keeps what went through, and can add a credential or change a message or a card.

It always puts its own address in the agent's card, or a client would go past it. That breaks the card's signature, which
checklist.py verifies without a relay.
"""

import http.client
import http.server
import json
import threading
import urllib.parse


class Relay:
    """Use it as a context manager. `address(url)` is where an agent at `url` is reached through the relay."""

    def __init__(self, target, token=None, message=None, card=None):
        self._target = urllib.parse.urlsplit(target)
        self.token, self.message, self.card = token, message, card
        self.seen = []
        relay = self

        class Handler(http.server.BaseHTTPRequestHandler):
            protocol_version = "HTTP/1.1"

            def handle_any(self):
                relay._handle(self)

            do_GET = do_POST = do_DELETE = do_PUT = do_HEAD = handle_any

            def log_message(self, *_):
                pass

        self._server = http.server.ThreadingHTTPServer(("127.0.0.1", 0), Handler)
        self._server.daemon_threads = True
        self.base = "http://127.0.0.1:%d" % self._server.server_address[1]

    def __enter__(self):
        threading.Thread(target=self._server.serve_forever, daemon=True).start()
        return self

    def __exit__(self, *_):
        self._server.shutdown()
        self._server.server_close()

    def address(self, url):
        return self.base + urllib.parse.urlsplit(url).path

    def methods(self):
        """The JSON-RPC methods that went through, in order."""
        return [entry["method"] for entry in self.seen if entry["method"]]

    def _handle(self, handler):
        length = int(handler.headers.get("Content-Length") or 0)
        body = handler.rfile.read(length) if length else b""
        try:
            request = json.loads(body) if body else {}
        except ValueError:
            request = {}
        entry = {"path": handler.path, "method": request.get("method") if isinstance(request, dict) else None, "status": 0, "type": "", "body": b""}
        self.seen.append(entry)
        if body and self.message:
            body = self.message(body)
        headers = {key: value for key, value in handler.headers.items() if key.lower() not in ("content-length", "connection")}
        if self.token:
            headers["Authorization"] = "Bearer " + self.token
        upstream = http.client.HTTPConnection(self._target.hostname, self._target.port, timeout=120)
        try:
            upstream.request(handler.command, handler.path, body=body or None, headers=headers)
            answer = upstream.getresponse()
            entry["status"], entry["type"] = answer.status, answer.getheader("Content-Type", "")
            handler.send_response(answer.status)
            for key, value in answer.getheaders():
                if key.lower() not in ("content-length", "transfer-encoding", "connection", "date", "server"):
                    handler.send_header(key, value)
            handler.send_header("Connection", "close")
            handler.end_headers()
            if handler.path.endswith("/agent-card.json"):
                text = answer.read().decode().replace("http://" + self._target.netloc, self.base)
                handler.wfile.write((self.card(text) if self.card else text).encode())
            while chunk := answer.read1(65536):
                entry["body"] += chunk
                handler.wfile.write(chunk)
                handler.wfile.flush()
        except (BrokenPipeError, ConnectionResetError, http.client.IncompleteRead):
            # One side went away in the middle of a stream.
            pass
        finally:
            upstream.close()
            handler.close_connection = True
