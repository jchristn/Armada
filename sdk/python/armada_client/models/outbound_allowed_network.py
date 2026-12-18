from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="OutboundAllowedNetwork")

_WIRE_NAMES = camel_names(
    "TenantId",
    "Network",
    "AddedByUserId",
    "CreatedUtc",
    "Reason",
)


@_attrs_define
class OutboundAllowedNetwork:
    """
    Attributes:
        tenant_id (str):
        network (str):
        added_by_user_id (str):
        created_utc (datetime.datetime):
        reason (None | str | Unset):
    """

    tenant_id: str
    network: str
    added_by_user_id: str
    created_utc: datetime.datetime
    reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tenant_id = self.tenant_id

        network = self.network

        added_by_user_id = self.added_by_user_id

        created_utc = utc_text(self.created_utc)

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "TenantId": tenant_id,
                "Network": network,
                "AddedByUserId": added_by_user_id,
                "CreatedUtc": created_utc,
            }
        )
        if reason is not UNSET:
            field_dict["Reason"] = reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        tenant_id = d.pop("TenantId")

        network = d.pop("Network")

        added_by_user_id = d.pop("AddedByUserId")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        outbound_allowed_network = cls(
            tenant_id=tenant_id,
            network=network,
            added_by_user_id=added_by_user_id,
            created_utc=created_utc,
            reason=reason,
        )

        outbound_allowed_network.additional_properties = d
        return outbound_allowed_network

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
