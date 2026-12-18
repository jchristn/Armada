from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_recommendation_apply_request import BlackBoxRecommendationApplyRequest
from ...models.black_box_recommendation_apply_result import BlackBoxRecommendationApplyResult
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    recommendation_id: str,
    *,
    body: BlackBoxRecommendationApplyRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/{id}/recommendations/{recommendation_id}/apply".format(
            id=quote(str(id), safe=""),
            recommendation_id=quote(str(recommendation_id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxRecommendationApplyResult | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = BlackBoxRecommendationApplyResult.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    recommendation_id: str,
    *,
    client: ArmadaClient,
    body: BlackBoxRecommendationApplyRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> BlackBoxRecommendationApplyResult | IdempotentReplayNotice:
    """Apply a configuration recommendation of a black box entry

     Applies one configuration recommendation's recorded applyAction (for example an update_vessel
    patch), with the same flow as recovery: dryRun defaults to true and returns the action and a
    confirmToken (10 minutes); the real run requires the token and is authorized as the underlying tool.
    409 BlackBoxConfirmationRequired without a valid token; 400 for an advice-only recommendation; 404
    for an unknown recommendation.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        recommendation_id (str): Recommendation ID from the entry's analysis
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (BlackBoxRecommendationApplyRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            recommendation_id=recommendation_id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    recommendation_id: str,
    *,
    client: ArmadaClient,
    body: BlackBoxRecommendationApplyRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> BlackBoxRecommendationApplyResult | IdempotentReplayNotice:
    """Apply a configuration recommendation of a black box entry

     Applies one configuration recommendation's recorded applyAction (for example an update_vessel
    patch), with the same flow as recovery: dryRun defaults to true and returns the action and a
    confirmToken (10 minutes); the real run requires the token and is authorized as the underlying tool.
    409 BlackBoxConfirmationRequired without a valid token; 400 for an advice-only recommendation; 404
    for an unknown recommendation.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        recommendation_id (str): Recommendation ID from the entry's analysis
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (BlackBoxRecommendationApplyRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            recommendation_id=recommendation_id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
