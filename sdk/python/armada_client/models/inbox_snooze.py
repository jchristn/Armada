from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="InboxSnooze")

_WIRE_NAMES = camel_names(
    "UserId",
    "TenantId",
    "EntityId",
    "Kind",
    "UntilUtc",
    "CreatedUtc",
)


@_attrs_define
class InboxSnooze:
    """
    Attributes:
        user_id (str):
        tenant_id (str):
        entity_id (str):
        kind (str):
        until_utc (datetime.datetime):
        created_utc (datetime.datetime):
    """

    user_id: str
    tenant_id: str
    entity_id: str
    kind: str
    until_utc: datetime.datetime
    created_utc: datetime.datetime
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        user_id = self.user_id

        tenant_id = self.tenant_id

        entity_id = self.entity_id

        kind = self.kind

        until_utc = utc_text(self.until_utc)

        created_utc = utc_text(self.created_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "UserId": user_id,
                "TenantId": tenant_id,
                "EntityId": entity_id,
                "Kind": kind,
                "UntilUtc": until_utc,
                "CreatedUtc": created_utc,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        user_id = d.pop("UserId")

        tenant_id = d.pop("TenantId")

        entity_id = d.pop("EntityId")

        kind = d.pop("Kind")

        until_utc = datetime.datetime.fromisoformat(d.pop("UntilUtc"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        inbox_snooze = cls(
            user_id=user_id,
            tenant_id=tenant_id,
            entity_id=entity_id,
            kind=kind,
            until_utc=until_utc,
            created_utc=created_utc,
        )

        inbox_snooze.additional_properties = d
        return inbox_snooze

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
