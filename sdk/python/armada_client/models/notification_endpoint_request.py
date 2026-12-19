from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.notification_event_severity_enum import NotificationEventSeverityEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="NotificationEndpointRequest")

_WIRE_NAMES = camel_names(
    "Name",
    "Url",
    "Events",
    "MinSeverity",
    "CredentialSecret",
    "CooldownSeconds",
    "Active",
    "RotateSecret",
)


@_attrs_define
class NotificationEndpointRequest:
    """
    Attributes:
        name (None | str | Unset):
        url (None | str | Unset):
        events (list[str] | None | Unset):
        min_severity (None | NotificationEventSeverityEnum | Unset):
        credential_secret (None | str | Unset):
        cooldown_seconds (int | None | Unset):
        active (bool | None | Unset):
        rotate_secret (bool | Unset):
    """

    name: None | str | Unset = UNSET
    url: None | str | Unset = UNSET
    events: list[str] | None | Unset = UNSET
    min_severity: None | NotificationEventSeverityEnum | Unset = UNSET
    credential_secret: None | str | Unset = UNSET
    cooldown_seconds: int | None | Unset = UNSET
    active: bool | None | Unset = UNSET
    rotate_secret: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        url: None | str | Unset
        if isinstance(self.url, Unset):
            url = UNSET
        else:
            url = self.url

        events: list[str] | None | Unset
        if isinstance(self.events, Unset):
            events = UNSET
        elif isinstance(self.events, list):
            events = self.events

        else:
            events = self.events

        min_severity: None | str | Unset
        if isinstance(self.min_severity, Unset):
            min_severity = UNSET
        elif isinstance(self.min_severity, NotificationEventSeverityEnum):
            min_severity = self.min_severity.value
        else:
            min_severity = self.min_severity

        credential_secret: None | str | Unset
        if isinstance(self.credential_secret, Unset):
            credential_secret = UNSET
        else:
            credential_secret = self.credential_secret

        cooldown_seconds: int | None | Unset
        if isinstance(self.cooldown_seconds, Unset):
            cooldown_seconds = UNSET
        else:
            cooldown_seconds = self.cooldown_seconds

        active: bool | None | Unset
        if isinstance(self.active, Unset):
            active = UNSET
        else:
            active = self.active

        rotate_secret = self.rotate_secret

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if name is not UNSET:
            field_dict["Name"] = name
        if url is not UNSET:
            field_dict["Url"] = url
        if events is not UNSET:
            field_dict["Events"] = events
        if min_severity is not UNSET:
            field_dict["MinSeverity"] = min_severity
        if credential_secret is not UNSET:
            field_dict["CredentialSecret"] = credential_secret
        if cooldown_seconds is not UNSET:
            field_dict["CooldownSeconds"] = cooldown_seconds
        if active is not UNSET:
            field_dict["Active"] = active
        if rotate_secret is not UNSET:
            field_dict["RotateSecret"] = rotate_secret

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

        def _parse_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        url = _parse_url(d.pop("Url", UNSET))

        def _parse_events(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                events_type_0 = cast(list[str], data)

                return events_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        events = _parse_events(d.pop("Events", UNSET))

        def _parse_min_severity(data: object) -> None | NotificationEventSeverityEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                min_severity_type_0 = NotificationEventSeverityEnum(data)

                return min_severity_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | NotificationEventSeverityEnum | Unset, data)

        min_severity = _parse_min_severity(d.pop("MinSeverity", UNSET))

        def _parse_credential_secret(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        credential_secret = _parse_credential_secret(d.pop("CredentialSecret", UNSET))

        def _parse_cooldown_seconds(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        cooldown_seconds = _parse_cooldown_seconds(d.pop("CooldownSeconds", UNSET))

        def _parse_active(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        active = _parse_active(d.pop("Active", UNSET))

        rotate_secret = d.pop("RotateSecret", UNSET)

        notification_endpoint_request = cls(
            name=name,
            url=url,
            events=events,
            min_severity=min_severity,
            credential_secret=credential_secret,
            cooldown_seconds=cooldown_seconds,
            active=active,
            rotate_secret=rotate_secret,
        )

        notification_endpoint_request.additional_properties = d
        return notification_endpoint_request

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
