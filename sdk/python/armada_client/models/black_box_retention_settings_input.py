from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxRetentionSettingsInput")

_WIRE_NAMES = camel_names(
    "RetentionDays",
    "ResolvedRetentionDays",
    "KeepLatestPerMission",
    "MaxEntriesPerVessel",
    "MaxTotalBytes",
    "DeleteWithMission",
    "DeleteWithVessel",
    "GcIntervalMinutes",
    "GcBatchSize",
    "OrphanGraceHours",
)


@_attrs_define
class BlackBoxRetentionSettingsInput:
    """
    Attributes:
        retention_days (int | Unset):
        resolved_retention_days (int | Unset):
        keep_latest_per_mission (bool | Unset):
        max_entries_per_vessel (int | Unset):
        max_total_bytes (int | Unset):
        delete_with_mission (bool | Unset):
        delete_with_vessel (bool | Unset):
        gc_interval_minutes (int | Unset):
        gc_batch_size (int | Unset):
        orphan_grace_hours (int | Unset):
    """

    retention_days: int | Unset = UNSET
    resolved_retention_days: int | Unset = UNSET
    keep_latest_per_mission: bool | Unset = UNSET
    max_entries_per_vessel: int | Unset = UNSET
    max_total_bytes: int | Unset = UNSET
    delete_with_mission: bool | Unset = UNSET
    delete_with_vessel: bool | Unset = UNSET
    gc_interval_minutes: int | Unset = UNSET
    gc_batch_size: int | Unset = UNSET
    orphan_grace_hours: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        retention_days = self.retention_days

        resolved_retention_days = self.resolved_retention_days

        keep_latest_per_mission = self.keep_latest_per_mission

        max_entries_per_vessel = self.max_entries_per_vessel

        max_total_bytes = self.max_total_bytes

        delete_with_mission = self.delete_with_mission

        delete_with_vessel = self.delete_with_vessel

        gc_interval_minutes = self.gc_interval_minutes

        gc_batch_size = self.gc_batch_size

        orphan_grace_hours = self.orphan_grace_hours

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if retention_days is not UNSET:
            field_dict["RetentionDays"] = retention_days
        if resolved_retention_days is not UNSET:
            field_dict["ResolvedRetentionDays"] = resolved_retention_days
        if keep_latest_per_mission is not UNSET:
            field_dict["KeepLatestPerMission"] = keep_latest_per_mission
        if max_entries_per_vessel is not UNSET:
            field_dict["MaxEntriesPerVessel"] = max_entries_per_vessel
        if max_total_bytes is not UNSET:
            field_dict["MaxTotalBytes"] = max_total_bytes
        if delete_with_mission is not UNSET:
            field_dict["DeleteWithMission"] = delete_with_mission
        if delete_with_vessel is not UNSET:
            field_dict["DeleteWithVessel"] = delete_with_vessel
        if gc_interval_minutes is not UNSET:
            field_dict["GcIntervalMinutes"] = gc_interval_minutes
        if gc_batch_size is not UNSET:
            field_dict["GcBatchSize"] = gc_batch_size
        if orphan_grace_hours is not UNSET:
            field_dict["OrphanGraceHours"] = orphan_grace_hours

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        retention_days = d.pop("RetentionDays", UNSET)

        resolved_retention_days = d.pop("ResolvedRetentionDays", UNSET)

        keep_latest_per_mission = d.pop("KeepLatestPerMission", UNSET)

        max_entries_per_vessel = d.pop("MaxEntriesPerVessel", UNSET)

        max_total_bytes = d.pop("MaxTotalBytes", UNSET)

        delete_with_mission = d.pop("DeleteWithMission", UNSET)

        delete_with_vessel = d.pop("DeleteWithVessel", UNSET)

        gc_interval_minutes = d.pop("GcIntervalMinutes", UNSET)

        gc_batch_size = d.pop("GcBatchSize", UNSET)

        orphan_grace_hours = d.pop("OrphanGraceHours", UNSET)

        black_box_retention_settings_input = cls(
            retention_days=retention_days,
            resolved_retention_days=resolved_retention_days,
            keep_latest_per_mission=keep_latest_per_mission,
            max_entries_per_vessel=max_entries_per_vessel,
            max_total_bytes=max_total_bytes,
            delete_with_mission=delete_with_mission,
            delete_with_vessel=delete_with_vessel,
            gc_interval_minutes=gc_interval_minutes,
            gc_batch_size=gc_batch_size,
            orphan_grace_hours=orphan_grace_hours,
        )

        black_box_retention_settings_input.additional_properties = d
        return black_box_retention_settings_input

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
