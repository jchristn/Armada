"""
Reading a whole list. A list call answers with one page, and the Admiral caps its size, so a list is never complete because
a large page was asked for. How one page leads to the next is known here and nowhere else in the package.
"""

from collections.abc import AsyncIterator, Awaitable, Callable, Iterator, Sequence
from typing import Any, Protocol, TypeVar

T_co = TypeVar("T_co", covariant=True)
T = TypeVar("T")

MAX_PAGE_SIZE = 1000
"""The largest page a list takes. A list with a lower cap uses its own and says so."""

MAX_PAGES = 10000
"""Where reading stops with an error, so that a list that never ends cannot hold a program."""

_PAGING = {"max_results", "skip", "continuation_token"}
_PAGING_WIRE = {"MaxResults", "Skip", "ContinuationToken"}


class Page(Protocol[T_co]):
    """One page of a list: what every EnumerationResultOf... has."""

    @property
    def objects(self) -> Sequence[T_co]: ...

    @property
    def continuation_token(self) -> Any: ...


class _Cursor:
    """Says what to ask for next. The one place that knows continuation tokens."""

    def __init__(self, arguments: dict[str, Any], max_results: int):
        self._arguments = arguments
        self._max_results = max(1, max_results)
        self._token: str | None = None
        self._tokens = 0
        self._seen: set[str] = set()

    def request(self) -> dict[str, Any]:
        """The arguments of the call for the next page."""
        paging: dict[str, Any] = {"max_results": self._max_results}
        if self._token is not None:
            paging["continuation_token"] = self._token
        body = self._arguments.get("body")
        if body is None:
            arguments = {name: value for name, value in self._arguments.items() if name not in _PAGING}
            return {**arguments, **paging}
        # A copy: the caller's query stays as it was.
        query = type(body).from_dict(
            {name: value for name, value in body.to_dict().items() if name not in _PAGING_WIRE}
        )
        for name, value in paging.items():
            setattr(query, name, value)
        return {**self._arguments, "body": query}

    def accept(self, page: Page[T]) -> list[T]:
        """The records of a page that no earlier page had. A list that changes while it is read moves records along."""
        fresh: list[T] = []
        for record in page.objects:
            key = getattr(record, "id", None)
            if isinstance(key, str) and key:
                if key in self._seen:
                    continue
                self._seen.add(key)
            fresh.append(record)
        return fresh

    def advance(self, page: Page[Any]) -> bool:
        """Go on to the next page. False when the page was the last."""
        token = page.continuation_token
        if not isinstance(token, str) or not token or token == self._token:
            return False
        self._token = token
        self._tokens += 1
        if self._tokens >= MAX_PAGES:
            raise RuntimeError(f"The list has more than {MAX_PAGES} pages. Narrow it with a filter.")
        return True


def iterate(call: Callable[..., Page[T]], *, max_results: int = MAX_PAGE_SIZE, **arguments: Any) -> Iterator[T]:
    """
    Every record of a list, read page by page as you go:

        for vessel in iterate(get_vessels.sync, client=client): ...
        for mission in iterate(post_missions_enumerate.sync, client=client, body=EnumerationQuery(status="Failed")): ...

    :param call: The sync function of a list call.
    :param max_results: Records to ask for at a time. The Admiral may give fewer.
    :param arguments: What the call takes, filters included. Paging arguments among them are ignored.
    """
    cursor = _Cursor(arguments, max_results)
    while True:
        page = call(**cursor.request())
        yield from cursor.accept(page)
        if not cursor.advance(page):
            return


async def iterate_async(
    call: Callable[..., Awaitable[Page[T]]], *, max_results: int = MAX_PAGE_SIZE, **arguments: Any
) -> AsyncIterator[T]:
    """The asynchronous form of iterate. Pass it the asyncio function of a list call."""
    cursor = _Cursor(arguments, max_results)
    while True:
        page = await call(**cursor.request())
        for record in cursor.accept(page):
            yield record
        if not cursor.advance(page):
            return
