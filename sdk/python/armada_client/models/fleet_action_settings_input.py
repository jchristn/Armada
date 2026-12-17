from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="FleetActionSettingsInput")

_WIRE_NAMES = camel_names(
    "Offline",
    "OfflineHarborIds",
    "MaxConcurrency",
    "DefaultTimeoutSeconds",
    "MaxOutputBytes",
    "RunRetentionDays",
)


@_attrs_define
class FleetActionSettingsInput:
    """
    Attributes:
        offline (bool | Unset):
        offline_harbor_ids (list[str] | Unset):
        max_concurrency (int | Unset):
        default_timeout_seconds (int | Unset):
        max_output_bytes (int | Unset):
        run_retention_days (int | Unset):
    """

    offline: bool | Unset = UNSET
    offline_harbor_ids: list[str] | Unset = UNSET
    max_concurrency: int | Unset = UNSET
    default_timeout_seconds: int | Unset = UNSET
    max_output_bytes: int | Unset = UNSET
    run_retention_days: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        offline = self.offline

        offline_harbor_ids: list[str] | Unset = UNSET
        if not isinstance(self.offline_harbor_ids, Unset):
            offline_harbor_ids = self.offline_harbor_ids

        max_concurrency = self.max_concurrency

        default_timeout_seconds = self.default_timeout_seconds

        max_output_bytes = self.max_output_bytes

        run_retention_days = self.run_retention_days

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if offline is not UNSET:
            field_dict["Offline"] = offline
        if offline_harbor_ids is not UNSET:
            field_dict["OfflineHarborIds"] = offline_harbor_ids
        if max_concurrency is not UNSET:
            field_dict["MaxConcurrency"] = max_concurrency
        if default_timeout_seconds is not UNSET:
            field_dict["DefaultTimeoutSeconds"] = default_timeout_seconds
        if max_output_bytes is not UNSET:
            field_dict["MaxOutputBytes"] = max_output_bytes
        if run_retention_days is not UNSET:
            field_dict["RunRetentionDays"] = run_retention_days

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        offline = d.pop("Offline", UNSET)

        offline_harbor_ids = cast(list[str], d.pop("OfflineHarborIds", UNSET))

        max_concurrency = d.pop("MaxConcurrency", UNSET)

        default_timeout_seconds = d.pop("DefaultTimeoutSeconds", UNSET)

        max_output_bytes = d.pop("MaxOutputBytes", UNSET)

        run_retention_days = d.pop("RunRetentionDays", UNSET)

        fleet_action_settings_input = cls(
            offline=offline,
            offline_harbor_ids=offline_harbor_ids,
            max_concurrency=max_concurrency,
            default_timeout_seconds=default_timeout_seconds,
            max_output_bytes=max_output_bytes,
            run_retention_days=run_retention_days,
        )

        fleet_action_settings_input.additional_properties = d
        return fleet_action_settings_input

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
