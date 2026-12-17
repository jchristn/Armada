from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="UsageCoverage")

_WIRE_NAMES = camel_names(
    "UnattributedRecords",
    "ExcludedUnattributedRecords",
    "NonMissionRecords",
    "MissionRecords",
    "KnownCostRecords",
    "SeriesTruncated",
    "Warning",
)


@_attrs_define
class UsageCoverage:
    """
    Attributes:
        unattributed_records (int):
        excluded_unattributed_records (int):
        non_mission_records (int):
        mission_records (int):
        known_cost_records (int):
        series_truncated (bool):
        warning (None | str | Unset):
    """

    unattributed_records: int
    excluded_unattributed_records: int
    non_mission_records: int
    mission_records: int
    known_cost_records: int
    series_truncated: bool
    warning: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        unattributed_records = self.unattributed_records

        excluded_unattributed_records = self.excluded_unattributed_records

        non_mission_records = self.non_mission_records

        mission_records = self.mission_records

        known_cost_records = self.known_cost_records

        series_truncated = self.series_truncated

        warning: None | str | Unset
        if isinstance(self.warning, Unset):
            warning = UNSET
        else:
            warning = self.warning

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "UnattributedRecords": unattributed_records,
                "ExcludedUnattributedRecords": excluded_unattributed_records,
                "NonMissionRecords": non_mission_records,
                "MissionRecords": mission_records,
                "KnownCostRecords": known_cost_records,
                "SeriesTruncated": series_truncated,
            }
        )
        if warning is not UNSET:
            field_dict["Warning"] = warning

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        unattributed_records = d.pop("UnattributedRecords")

        excluded_unattributed_records = d.pop("ExcludedUnattributedRecords")

        non_mission_records = d.pop("NonMissionRecords")

        mission_records = d.pop("MissionRecords")

        known_cost_records = d.pop("KnownCostRecords")

        series_truncated = d.pop("SeriesTruncated")

        def _parse_warning(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        warning = _parse_warning(d.pop("Warning", UNSET))

        usage_coverage = cls(
            unattributed_records=unattributed_records,
            excluded_unattributed_records=excluded_unattributed_records,
            non_mission_records=non_mission_records,
            mission_records=mission_records,
            known_cost_records=known_cost_records,
            series_truncated=series_truncated,
            warning=warning,
        )

        usage_coverage.additional_properties = d
        return usage_coverage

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
