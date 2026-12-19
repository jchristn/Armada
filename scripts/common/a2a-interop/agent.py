"""An agent written with the A2A project's Python SDK (a2a-sdk), so nothing in it comes from Armada or Voltaic.

It is what `armada a2a send` and a remote employee are tried against. Its card is at the root and its interfaces are not,
as the specification allows: JSON-RPC at /rpc and HTTP+JSON below /rest. What a message makes it do:

    wait <seconds>   works that long, then answers
    ask              asks which branch, and answers the next message of the task
    fail, reject     ends that way
    anything else    "Reviewed: <the message>"
"""

import asyncio
import hmac
import socket
import threading

import uvicorn
from a2a.helpers import new_text_message
from a2a.server.agent_execution import AgentExecutor
from a2a.server.request_handlers import DefaultRequestHandler
from a2a.server.routes import create_agent_card_routes, create_jsonrpc_routes, create_rest_routes
from a2a.server.tasks import InMemoryTaskStore, TaskUpdater
from a2a.types import a2a_pb2 as a2a
from starlette.applications import Starlette
from starlette.responses import JSONResponse


class Reviewer(AgentExecutor):
    """Does what the message says."""

    async def execute(self, context, event_queue):
        text = context.get_user_input().strip()
        if context.current_task is None:
            status = a2a.TaskStatus(state=a2a.TASK_STATE_SUBMITTED)
            await event_queue.enqueue_event(a2a.Task(id=context.task_id, context_id=context.context_id, status=status, history=[context.message]))
        task = TaskUpdater(event_queue, context.task_id, context.context_id)
        await task.start_work()
        word, _, rest = text.partition(" ")
        if word == "wait":
            await asyncio.sleep(float(rest or 1))
        elif word == "ask":
            await task.requires_input(task.new_agent_message([a2a.Part(text="Which branch?")]))
            return
        elif word == "fail":
            await task.failed(task.new_agent_message([a2a.Part(text="The review broke off.")]))
            return
        elif word == "reject":
            await task.reject(task.new_agent_message([a2a.Part(text="This agent reviews code only.")]))
            return
        await task.add_artifact([a2a.Part(text="Reviewed: " + text)], name="review")
        await task.complete()

    async def cancel(self, context, event_queue):
        await TaskUpdater(event_queue, context.task_id, context.context_id).cancel()


class Agent:
    """The running agent. Use it as a context manager; `url` is where its card is."""

    def __init__(self, token=None, bindings=("JSONRPC", "HTTP+JSON"), streaming=True):
        listener = socket.socket()
        listener.bind(("127.0.0.1", 0))
        self._listener = listener
        self.url = "http://127.0.0.1:%d" % listener.getsockname()[1]
        paths = {"JSONRPC": "/rpc", "HTTP+JSON": "/rest"}
        card = a2a.AgentCard(
            name="Python reviewer", description="Reviews a change.", version="1.0.0",
            supported_interfaces=[a2a.AgentInterface(url=self.url + paths[b], protocol_binding=b, protocol_version="1.0") for b in bindings],
            capabilities=a2a.AgentCapabilities(streaming=streaming), default_input_modes=["text/plain"], default_output_modes=["text/plain"],
            skills=[a2a.AgentSkill(id="review", name="Review", description="Says whether a change is safe.", tags=["review"])])
        handler = DefaultRequestHandler(agent_executor=Reviewer(), task_store=InMemoryTaskStore(), agent_card=card)
        routes = list(create_agent_card_routes(card))
        if "JSONRPC" in bindings:
            routes += create_jsonrpc_routes(handler, "/rpc")
        if "HTTP+JSON" in bindings:
            routes += create_rest_routes(handler, path_prefix="/rest")
        app = Starlette(routes=routes)

        @app.middleware("http")
        async def credential(request, call_next):
            sent = request.headers.get("authorization", "")
            if token and "/.well-known/" not in request.url.path and not hmac.compare_digest(sent, "Bearer " + token):
                return JSONResponse({"detail": "A credential is needed."}, 401, {"WWW-Authenticate": "Bearer"})
            return await call_next(request)

        self._server = uvicorn.Server(uvicorn.Config(app, log_level="warning"))
        self._thread = threading.Thread(target=self._server.run, kwargs={"sockets": [listener]}, daemon=True)

    def __enter__(self):
        self._thread.start()
        while not self._server.started:
            if not self._thread.is_alive():
                raise RuntimeError("The agent did not start.")
        return self

    def __exit__(self, *_):
        self._server.should_exit = True
        self._thread.join(10)
