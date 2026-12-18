from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.trigger_receipt import TriggerReceipt


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/triggers/{id}/webhook".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> TriggerReceipt:
    if response.status_code == 200:
        response_200 = TriggerReceipt.from_dict(response.json())

        return response_200

    if response.status_code == 202:
        response_202 = TriggerReceipt.from_dict(response.json())

        return response_202

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> TriggerReceipt:
    """Deliver to a trigger

     Where a sender posts. No credential: a Webhook trigger checks X-Armada-Signature (t=<unix
    seconds>,v1=<hex HMAC-SHA256 of '<t>.<body>' under the signing secret>, within 300 seconds of the
    Admiral's clock), a GitHub trigger X-Hub-Signature-256 with X-GitHub-Event and X-GitHub-Delivery. A
    delivery seen before answers 200 Replayed and starts nothing; more than 256 KiB answers 413
    PayloadTooLarge; over the trigger's rate (or a hosted tenant's) 429; a trigger turned off 403
    TriggerDisabled; a wrong or stale signature 401 BadSignature. An accepted delivery answers 202 and
    starts its work after the trigger has been quiet for a few seconds, batched with any others. Every
    delivery is recorded as a fire. See docs/TRIGGERS.md.

    Args:
        id (str): Trigger ID (trg_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> TriggerReceipt:
    """Deliver to a trigger

     Where a sender posts. No credential: a Webhook trigger checks X-Armada-Signature (t=<unix
    seconds>,v1=<hex HMAC-SHA256 of '<t>.<body>' under the signing secret>, within 300 seconds of the
    Admiral's clock), a GitHub trigger X-Hub-Signature-256 with X-GitHub-Event and X-GitHub-Delivery. A
    delivery seen before answers 200 Replayed and starts nothing; more than 256 KiB answers 413
    PayloadTooLarge; over the trigger's rate (or a hosted tenant's) 429; a trigger turned off 403
    TriggerDisabled; a wrong or stale signature 401 BadSignature. An accepted delivery answers 202 and
    starts its work after the trigger has been quiet for a few seconds, batched with any others. Every
    delivery is recorded as a fire. See docs/TRIGGERS.md.

    Args:
        id (str): Trigger ID (trg_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
