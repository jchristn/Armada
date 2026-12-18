from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.evaluate_captain_request import EvaluateCaptainRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.model_probe_run import ModelProbeRun
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: EvaluateCaptainRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/captains/{id}/evaluate".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | ModelProbeRun:
    if response.status_code == 201:
        response_201 = ModelProbeRun.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EvaluateCaptainRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | ModelProbeRun:
    """Evaluate a captain

     Starts an Evaluate. Quick (the default): mechanical probes (output contract, served context, ASCII
    and format rules, tool calling, speed, determinism) run through the captain's own runtime as Harbor
    jobs. Full: the Quick probes plus a fixture battery run (packs: default those matching the languages
    of the tenant's repositories; employees: default all the captain is allowed), then an evaluator
    captain (default the highest-tier idle captain of a different model family; a same-family evaluator
    only when no other is idle, with a warning) grades the subjective attempts and writes strengths and
    weaknesses from the mechanical counts, which are validated; a narrative that does not parse or cites
    wrong counts is rejected with the reason and the mechanical report kept. A complete Full report is
    recorded as an advisory model profile revision; nothing changes routing, employee captain lists or
    prompts. Returns the queued run at once; poll GET /api/v1/model-probe-runs/{id}. Evaluation work is
    flagged isEvaluation and never counts in production scorecards or alerts; it has its own token
    budget and concurrency limit (per inference host). Global admins and tenant admins of the captain's
    tenant only (403 otherwise).

    Args:
        id (str): Captain ID (cpt_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (EvaluateCaptainRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: EvaluateCaptainRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | ModelProbeRun:
    """Evaluate a captain

     Starts an Evaluate. Quick (the default): mechanical probes (output contract, served context, ASCII
    and format rules, tool calling, speed, determinism) run through the captain's own runtime as Harbor
    jobs. Full: the Quick probes plus a fixture battery run (packs: default those matching the languages
    of the tenant's repositories; employees: default all the captain is allowed), then an evaluator
    captain (default the highest-tier idle captain of a different model family; a same-family evaluator
    only when no other is idle, with a warning) grades the subjective attempts and writes strengths and
    weaknesses from the mechanical counts, which are validated; a narrative that does not parse or cites
    wrong counts is rejected with the reason and the mechanical report kept. A complete Full report is
    recorded as an advisory model profile revision; nothing changes routing, employee captain lists or
    prompts. Returns the queued run at once; poll GET /api/v1/model-probe-runs/{id}. Evaluation work is
    flagged isEvaluation and never counts in production scorecards or alerts; it has its own token
    budget and concurrency limit (per inference host). Global admins and tenant admins of the captain's
    tenant only (403 otherwise).

    Args:
        id (str): Captain ID (cpt_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (EvaluateCaptainRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
