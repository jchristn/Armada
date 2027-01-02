from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.usage_selection_band_enum import UsageSelectionBandEnum
from ..models.usage_snapshot_status_enum import UsageSnapshotStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.runtime_login_usage_group import RuntimeLoginUsageGroup


T = TypeVar("T", bound="RuntimeLoginUsageSummary")

_WIRE_NAMES = camel_names(
    "Band",
    "Stale",
    "SnapshotCount",
    "FiveHourUsedPercent",
    "FiveHourResetsUtc",
    "WeeklyUsedPercent",
    "WeeklyResetsUtc",
    "RemainingPercent",
    "ObservedUtc",
    "Status",
    "Groups",
)


@_attrs_define
class RuntimeLoginUsageSummary:
    """
    Attributes:
        band (UsageSelectionBandEnum):
        stale (bool):
        snapshot_count (int):
        five_hour_used_percent (float | None | Unset):
        five_hour_resets_utc (datetime.datetime | None | Unset):
        weekly_used_percent (float | None | Unset):
        weekly_resets_utc (datetime.datetime | None | Unset):
        remaining_percent (float | None | Unset):
        observed_utc (datetime.datetime | None | Unset):
        status (None | Unset | UsageSnapshotStatusEnum):
        groups (list[RuntimeLoginUsageGroup] | None | Unset):
    """

    band: UsageSelectionBandEnum
    stale: bool
    snapshot_count: int
    five_hour_used_percent: float | None | Unset = UNSET
    five_hour_resets_utc: datetime.datetime | None | Unset = UNSET
    weekly_used_percent: float | None | Unset = UNSET
    weekly_resets_utc: datetime.datetime | None | Unset = UNSET
    remaining_percent: float | None | Unset = UNSET
    observed_utc: datetime.datetime | None | Unset = UNSET
    status: None | Unset | UsageSnapshotStatusEnum = UNSET
    groups: list[RuntimeLoginUsageGroup] | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        band = self.band.value

        stale = self.stale

        snapshot_count = self.snapshot_count

        five_hour_used_percent: float | None | Unset
        if isinstance(self.five_hour_used_percent, Unset):
            five_hour_used_percent = UNSET
        else:
            five_hour_used_percent = self.five_hour_used_percent

        five_hour_resets_utc: None | str | Unset
        if isinstance(self.five_hour_resets_utc, Unset):
            five_hour_resets_utc = UNSET
        elif isinstance(self.five_hour_resets_utc, datetime.datetime):
            five_hour_resets_utc = utc_text(self.five_hour_resets_utc)
        else:
            five_hour_resets_utc = self.five_hour_resets_utc

        weekly_used_percent: float | None | Unset
        if isinstance(self.weekly_used_percent, Unset):
            weekly_used_percent = UNSET
        else:
            weekly_used_percent = self.weekly_used_percent

        weekly_resets_utc: None | str | Unset
        if isinstance(self.weekly_resets_utc, Unset):
            weekly_resets_utc = UNSET
        elif isinstance(self.weekly_resets_utc, datetime.datetime):
            weekly_resets_utc = utc_text(self.weekly_resets_utc)
        else:
            weekly_resets_utc = self.weekly_resets_utc

        remaining_percent: float | None | Unset
        if isinstance(self.remaining_percent, Unset):
            remaining_percent = UNSET
        else:
            remaining_percent = self.remaining_percent

        observed_utc: None | str | Unset
        if isinstance(self.observed_utc, Unset):
            observed_utc = UNSET
        elif isinstance(self.observed_utc, datetime.datetime):
            observed_utc = utc_text(self.observed_utc)
        else:
            observed_utc = self.observed_utc

        status: None | str | Unset
        if isinstance(self.status, Unset):
            status = UNSET
        elif isinstance(self.status, UsageSnapshotStatusEnum):
            status = self.status.value
        else:
            status = self.status

        groups: list[dict[str, Any]] | None | Unset
        if isinstance(self.groups, Unset):
            groups = UNSET
        elif isinstance(self.groups, list):
            groups = []
            for groups_type_0_item_data in self.groups:
                groups_type_0_item = groups_type_0_item_data.to_dict()
                groups.append(groups_type_0_item)

        else:
            groups = self.groups

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Band": band,
                "Stale": stale,
                "SnapshotCount": snapshot_count,
            }
        )
        if five_hour_used_percent is not UNSET:
            field_dict["FiveHourUsedPercent"] = five_hour_used_percent
        if five_hour_resets_utc is not UNSET:
            field_dict["FiveHourResetsUtc"] = five_hour_resets_utc
        if weekly_used_percent is not UNSET:
            field_dict["WeeklyUsedPercent"] = weekly_used_percent
        if weekly_resets_utc is not UNSET:
            field_dict["WeeklyResetsUtc"] = weekly_resets_utc
        if remaining_percent is not UNSET:
            field_dict["RemainingPercent"] = remaining_percent
        if observed_utc is not UNSET:
            field_dict["ObservedUtc"] = observed_utc
        if status is not UNSET:
            field_dict["Status"] = status
        if groups is not UNSET:
            field_dict["Groups"] = groups

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.runtime_login_usage_group import RuntimeLoginUsageGroup  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        band = UsageSelectionBandEnum(d.pop("Band"))

        stale = d.pop("Stale")

        snapshot_count = d.pop("SnapshotCount")

        def _parse_five_hour_used_percent(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        five_hour_used_percent = _parse_five_hour_used_percent(d.pop("FiveHourUsedPercent", UNSET))

        def _parse_five_hour_resets_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                five_hour_resets_utc_type_0 = datetime.datetime.fromisoformat(data)

                return five_hour_resets_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        five_hour_resets_utc = _parse_five_hour_resets_utc(d.pop("FiveHourResetsUtc", UNSET))

        def _parse_weekly_used_percent(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        weekly_used_percent = _parse_weekly_used_percent(d.pop("WeeklyUsedPercent", UNSET))

        def _parse_weekly_resets_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                weekly_resets_utc_type_0 = datetime.datetime.fromisoformat(data)

                return weekly_resets_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        weekly_resets_utc = _parse_weekly_resets_utc(d.pop("WeeklyResetsUtc", UNSET))

        def _parse_remaining_percent(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        remaining_percent = _parse_remaining_percent(d.pop("RemainingPercent", UNSET))

        def _parse_observed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                observed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return observed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        observed_utc = _parse_observed_utc(d.pop("ObservedUtc", UNSET))

        def _parse_status(data: object) -> None | Unset | UsageSnapshotStatusEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                status_type_0 = UsageSnapshotStatusEnum(data)

                return status_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | UsageSnapshotStatusEnum, data)

        status = _parse_status(d.pop("Status", UNSET))

        def _parse_groups(data: object) -> list[RuntimeLoginUsageGroup] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                groups_type_0 = []
                _groups_type_0 = data
                for groups_type_0_item_data in _groups_type_0:
                    groups_type_0_item = RuntimeLoginUsageGroup.from_dict(groups_type_0_item_data)

                    groups_type_0.append(groups_type_0_item)

                return groups_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[RuntimeLoginUsageGroup] | None | Unset, data)

        groups = _parse_groups(d.pop("Groups", UNSET))

        runtime_login_usage_summary = cls(
            band=band,
            stale=stale,
            snapshot_count=snapshot_count,
            five_hour_used_percent=five_hour_used_percent,
            five_hour_resets_utc=five_hour_resets_utc,
            weekly_used_percent=weekly_used_percent,
            weekly_resets_utc=weekly_resets_utc,
            remaining_percent=remaining_percent,
            observed_utc=observed_utc,
            status=status,
            groups=groups,
        )

        runtime_login_usage_summary.additional_properties = d
        return runtime_login_usage_summary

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
