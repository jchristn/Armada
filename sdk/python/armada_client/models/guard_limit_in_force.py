from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.guard_limit_scope_enum import GuardLimitScopeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="GuardLimitInForce")

_WIRE_NAMES = camel_names(
    "Setting",
    "Unit",
    "Enabled",
    "Limit",
    "Source",
    "SourceId",
    "Used",
)


@_attrs_define
class GuardLimitInForce:
    """
    Attributes:
        setting (str):
        unit (str):
        enabled (bool):
        limit (int):
        source (GuardLimitScopeEnum):
        source_id (None | str | Unset):
        used (int | None | Unset):
    """

    setting: str
    unit: str
    enabled: bool
    limit: int
    source: GuardLimitScopeEnum
    source_id: None | str | Unset = UNSET
    used: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        setting = self.setting

        unit = self.unit

        enabled = self.enabled

        limit = self.limit

        source = self.source.value

        source_id: None | str | Unset
        if isinstance(self.source_id, Unset):
            source_id = UNSET
        else:
            source_id = self.source_id

        used: int | None | Unset
        if isinstance(self.used, Unset):
            used = UNSET
        else:
            used = self.used

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Setting": setting,
                "Unit": unit,
                "Enabled": enabled,
                "Limit": limit,
                "Source": source,
            }
        )
        if source_id is not UNSET:
            field_dict["SourceId"] = source_id
        if used is not UNSET:
            field_dict["Used"] = used

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        setting = d.pop("Setting")

        unit = d.pop("Unit")

        enabled = d.pop("Enabled")

        limit = d.pop("Limit")

        source = GuardLimitScopeEnum(d.pop("Source"))

        def _parse_source_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_id = _parse_source_id(d.pop("SourceId", UNSET))

        def _parse_used(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        used = _parse_used(d.pop("Used", UNSET))

        guard_limit_in_force = cls(
            setting=setting,
            unit=unit,
            enabled=enabled,
            limit=limit,
            source=source,
            source_id=source_id,
            used=used,
        )

        guard_limit_in_force.additional_properties = d
        return guard_limit_in_force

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
