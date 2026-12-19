from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.guard_limit_scope_enum import GuardLimitScopeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="GuardLimit")

_WIRE_NAMES = camel_names(
    "TenantId",
    "Scope",
    "ScopeId",
    "Setting",
    "Enabled",
    "Limit",
    "SetUtc",
    "SetByUserId",
)


@_attrs_define
class GuardLimit:
    """
    Attributes:
        tenant_id (str):
        scope (GuardLimitScopeEnum):
        scope_id (str):
        setting (str):
        enabled (bool):
        limit (int):
        set_utc (datetime.datetime):
        set_by_user_id (None | str | Unset):
    """

    tenant_id: str
    scope: GuardLimitScopeEnum
    scope_id: str
    setting: str
    enabled: bool
    limit: int
    set_utc: datetime.datetime
    set_by_user_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tenant_id = self.tenant_id

        scope = self.scope.value

        scope_id = self.scope_id

        setting = self.setting

        enabled = self.enabled

        limit = self.limit

        set_utc = utc_text(self.set_utc)

        set_by_user_id: None | str | Unset
        if isinstance(self.set_by_user_id, Unset):
            set_by_user_id = UNSET
        else:
            set_by_user_id = self.set_by_user_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "TenantId": tenant_id,
                "Scope": scope,
                "ScopeId": scope_id,
                "Setting": setting,
                "Enabled": enabled,
                "Limit": limit,
                "SetUtc": set_utc,
            }
        )
        if set_by_user_id is not UNSET:
            field_dict["SetByUserId"] = set_by_user_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        tenant_id = d.pop("TenantId")

        scope = GuardLimitScopeEnum(d.pop("Scope"))

        scope_id = d.pop("ScopeId")

        setting = d.pop("Setting")

        enabled = d.pop("Enabled")

        limit = d.pop("Limit")

        set_utc = datetime.datetime.fromisoformat(d.pop("SetUtc"))

        def _parse_set_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        set_by_user_id = _parse_set_by_user_id(d.pop("SetByUserId", UNSET))

        guard_limit = cls(
            tenant_id=tenant_id,
            scope=scope,
            scope_id=scope_id,
            setting=setting,
            enabled=enabled,
            limit=limit,
            set_utc=set_utc,
            set_by_user_id=set_by_user_id,
        )

        guard_limit.additional_properties = d
        return guard_limit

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
