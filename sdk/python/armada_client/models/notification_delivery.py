from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.notification_delivery_state_enum import NotificationDeliveryStateEnum
from ..models.notification_event_severity_enum import NotificationEventSeverityEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="NotificationDelivery")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "EndpointId",
    "EventName",
    "Severity",
    "DedupeKey",
    "Payload",
    "State",
    "Attempts",
    "IsTest",
    "CreatedUtc",
    "LastUpdateUtc",
    "SubjectType",
    "SubjectId",
    "NextAttemptUtc",
    "StatusCode",
    "Error",
    "DeliveredUtc",
)


@_attrs_define
class NotificationDelivery:
    """
    Attributes:
        id (str):
        tenant_id (str):
        endpoint_id (str):
        event_name (str):
        severity (NotificationEventSeverityEnum):
        dedupe_key (str):
        payload (str):
        state (NotificationDeliveryStateEnum):
        attempts (int):
        is_test (bool):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        subject_type (None | str | Unset):
        subject_id (None | str | Unset):
        next_attempt_utc (datetime.datetime | None | Unset):
        status_code (int | None | Unset):
        error (None | str | Unset):
        delivered_utc (datetime.datetime | None | Unset):
    """

    id: str
    tenant_id: str
    endpoint_id: str
    event_name: str
    severity: NotificationEventSeverityEnum
    dedupe_key: str
    payload: str
    state: NotificationDeliveryStateEnum
    attempts: int
    is_test: bool
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    subject_type: None | str | Unset = UNSET
    subject_id: None | str | Unset = UNSET
    next_attempt_utc: datetime.datetime | None | Unset = UNSET
    status_code: int | None | Unset = UNSET
    error: None | str | Unset = UNSET
    delivered_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        endpoint_id = self.endpoint_id

        event_name = self.event_name

        severity = self.severity.value

        dedupe_key = self.dedupe_key

        payload = self.payload

        state = self.state.value

        attempts = self.attempts

        is_test = self.is_test

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        subject_type: None | str | Unset
        if isinstance(self.subject_type, Unset):
            subject_type = UNSET
        else:
            subject_type = self.subject_type

        subject_id: None | str | Unset
        if isinstance(self.subject_id, Unset):
            subject_id = UNSET
        else:
            subject_id = self.subject_id

        next_attempt_utc: None | str | Unset
        if isinstance(self.next_attempt_utc, Unset):
            next_attempt_utc = UNSET
        elif isinstance(self.next_attempt_utc, datetime.datetime):
            next_attempt_utc = utc_text(self.next_attempt_utc)
        else:
            next_attempt_utc = self.next_attempt_utc

        status_code: int | None | Unset
        if isinstance(self.status_code, Unset):
            status_code = UNSET
        else:
            status_code = self.status_code

        error: None | str | Unset
        if isinstance(self.error, Unset):
            error = UNSET
        else:
            error = self.error

        delivered_utc: None | str | Unset
        if isinstance(self.delivered_utc, Unset):
            delivered_utc = UNSET
        elif isinstance(self.delivered_utc, datetime.datetime):
            delivered_utc = utc_text(self.delivered_utc)
        else:
            delivered_utc = self.delivered_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "EndpointId": endpoint_id,
                "EventName": event_name,
                "Severity": severity,
                "DedupeKey": dedupe_key,
                "Payload": payload,
                "State": state,
                "Attempts": attempts,
                "IsTest": is_test,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if subject_type is not UNSET:
            field_dict["SubjectType"] = subject_type
        if subject_id is not UNSET:
            field_dict["SubjectId"] = subject_id
        if next_attempt_utc is not UNSET:
            field_dict["NextAttemptUtc"] = next_attempt_utc
        if status_code is not UNSET:
            field_dict["StatusCode"] = status_code
        if error is not UNSET:
            field_dict["Error"] = error
        if delivered_utc is not UNSET:
            field_dict["DeliveredUtc"] = delivered_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        endpoint_id = d.pop("EndpointId")

        event_name = d.pop("EventName")

        severity = NotificationEventSeverityEnum(d.pop("Severity"))

        dedupe_key = d.pop("DedupeKey")

        payload = d.pop("Payload")

        state = NotificationDeliveryStateEnum(d.pop("State"))

        attempts = d.pop("Attempts")

        is_test = d.pop("IsTest")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_subject_type(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        subject_type = _parse_subject_type(d.pop("SubjectType", UNSET))

        def _parse_subject_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        subject_id = _parse_subject_id(d.pop("SubjectId", UNSET))

        def _parse_next_attempt_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                next_attempt_utc_type_0 = datetime.datetime.fromisoformat(data)

                return next_attempt_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        next_attempt_utc = _parse_next_attempt_utc(d.pop("NextAttemptUtc", UNSET))

        def _parse_status_code(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        status_code = _parse_status_code(d.pop("StatusCode", UNSET))

        def _parse_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error = _parse_error(d.pop("Error", UNSET))

        def _parse_delivered_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                delivered_utc_type_0 = datetime.datetime.fromisoformat(data)

                return delivered_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        delivered_utc = _parse_delivered_utc(d.pop("DeliveredUtc", UNSET))

        notification_delivery = cls(
            id=id,
            tenant_id=tenant_id,
            endpoint_id=endpoint_id,
            event_name=event_name,
            severity=severity,
            dedupe_key=dedupe_key,
            payload=payload,
            state=state,
            attempts=attempts,
            is_test=is_test,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            subject_type=subject_type,
            subject_id=subject_id,
            next_attempt_utc=next_attempt_utc,
            status_code=status_code,
            error=error,
            delivered_utc=delivered_utc,
        )

        notification_delivery.additional_properties = d
        return notification_delivery

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
