from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.notification_event_severity_enum import NotificationEventSeverityEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="NotificationEndpoint")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "Name",
    "Url",
    "Events",
    "MinSeverity",
    "CooldownSeconds",
    "Active",
    "CreatedUtc",
    "LastUpdateUtc",
    "SigningSecretId",
    "CredentialSecretId",
    "CreatedByUserId",
)


@_attrs_define
class NotificationEndpoint:
    """
    Attributes:
        id (str):
        tenant_id (str):
        name (str):
        url (str):
        events (list[str]):
        min_severity (NotificationEventSeverityEnum):
        cooldown_seconds (int):
        active (bool):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        signing_secret_id (None | str | Unset):
        credential_secret_id (None | str | Unset):
        created_by_user_id (None | str | Unset):
    """

    id: str
    tenant_id: str
    name: str
    url: str
    events: list[str]
    min_severity: NotificationEventSeverityEnum
    cooldown_seconds: int
    active: bool
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    signing_secret_id: None | str | Unset = UNSET
    credential_secret_id: None | str | Unset = UNSET
    created_by_user_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        name = self.name

        url = self.url

        events = self.events

        min_severity = self.min_severity.value

        cooldown_seconds = self.cooldown_seconds

        active = self.active

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        signing_secret_id: None | str | Unset
        if isinstance(self.signing_secret_id, Unset):
            signing_secret_id = UNSET
        else:
            signing_secret_id = self.signing_secret_id

        credential_secret_id: None | str | Unset
        if isinstance(self.credential_secret_id, Unset):
            credential_secret_id = UNSET
        else:
            credential_secret_id = self.credential_secret_id

        created_by_user_id: None | str | Unset
        if isinstance(self.created_by_user_id, Unset):
            created_by_user_id = UNSET
        else:
            created_by_user_id = self.created_by_user_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "Name": name,
                "Url": url,
                "Events": events,
                "MinSeverity": min_severity,
                "CooldownSeconds": cooldown_seconds,
                "Active": active,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if signing_secret_id is not UNSET:
            field_dict["SigningSecretId"] = signing_secret_id
        if credential_secret_id is not UNSET:
            field_dict["CredentialSecretId"] = credential_secret_id
        if created_by_user_id is not UNSET:
            field_dict["CreatedByUserId"] = created_by_user_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        name = d.pop("Name")

        url = d.pop("Url")

        events = cast(list[str], d.pop("Events"))

        min_severity = NotificationEventSeverityEnum(d.pop("MinSeverity"))

        cooldown_seconds = d.pop("CooldownSeconds")

        active = d.pop("Active")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_signing_secret_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        signing_secret_id = _parse_signing_secret_id(d.pop("SigningSecretId", UNSET))

        def _parse_credential_secret_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        credential_secret_id = _parse_credential_secret_id(d.pop("CredentialSecretId", UNSET))

        def _parse_created_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_user_id = _parse_created_by_user_id(d.pop("CreatedByUserId", UNSET))

        notification_endpoint = cls(
            id=id,
            tenant_id=tenant_id,
            name=name,
            url=url,
            events=events,
            min_severity=min_severity,
            cooldown_seconds=cooldown_seconds,
            active=active,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            signing_secret_id=signing_secret_id,
            credential_secret_id=credential_secret_id,
            created_by_user_id=created_by_user_id,
        )

        notification_endpoint.additional_properties = d
        return notification_endpoint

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
