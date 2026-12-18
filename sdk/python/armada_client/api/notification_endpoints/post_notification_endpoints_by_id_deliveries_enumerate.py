import datetime
from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_notification_delivery import EnumerationResultOfNotificationDelivery
from ...models.notification_delivery_query import NotificationDeliveryQuery
from ...models.post_notification_endpoints_by_id_deliveries_enumerate_order import (
    PostNotificationEndpointsByIdDeliveriesEnumerateOrder,
)
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    id: str,
    *,
    body: NotificationDeliveryQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    event_name: str | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostNotificationEndpointsByIdDeliveriesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["eventName"] = event_name

    params["status"] = status

    json_order: str | Unset = UNSET
    if not isinstance(order, Unset):
        json_order = order.value

    params["order"] = json_order

    json_created_after: str | Unset = UNSET
    if not isinstance(created_after, Unset):
        json_created_after = utc_text(created_after)
    params["createdAfter"] = json_created_after

    json_created_before: str | Unset = UNSET
    if not isinstance(created_before, Unset):
        json_created_before = utc_text(created_before)
    params["createdBefore"] = json_created_before

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/notification-endpoints/{id}/deliveries/enumerate".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfNotificationDelivery:
    if response.status_code == 200:
        response_200 = EnumerationResultOfNotificationDelivery.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: NotificationDeliveryQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    event_name: str | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostNotificationEndpointsByIdDeliveriesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfNotificationDelivery:
    """Enumerate the deliveries of a notification endpoint

     The delivery log, newest first: each event sent or to be sent, its state (Pending, Delivered,
    Failed, Suppressed), attempts, the last status and error, and the body that was signed. EventName
    and Status filter.

    Args:
        id (str): Notification endpoint ID (nep_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        event_name (str | Unset): Filter: eventName
        status (str | Unset): Filter: status
        order (PostNotificationEndpointsByIdDeliveriesEnumerateOrder | Unset): CreatedDescending
            (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (NotificationDeliveryQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            event_name=event_name,
            status=status,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: NotificationDeliveryQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    event_name: str | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostNotificationEndpointsByIdDeliveriesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfNotificationDelivery:
    """Enumerate the deliveries of a notification endpoint

     The delivery log, newest first: each event sent or to be sent, its state (Pending, Delivered,
    Failed, Suppressed), attempts, the last status and error, and the body that was signed. EventName
    and Status filter.

    Args:
        id (str): Notification endpoint ID (nep_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        event_name (str | Unset): Filter: eventName
        status (str | Unset): Filter: status
        order (PostNotificationEndpointsByIdDeliveriesEnumerateOrder | Unset): CreatedDescending
            (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (NotificationDeliveryQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            event_name=event_name,
            status=status,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
