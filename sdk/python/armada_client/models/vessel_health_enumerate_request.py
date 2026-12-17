from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.vessel_divergence_filter_enum import VesselDivergenceFilterEnum
from ..models.vessel_health_sort_enum import VesselHealthSortEnum
from ..models.vessel_health_status_enum import VesselHealthStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="VesselHealthEnumerateRequest")

_WIRE_NAMES = camel_names(
    "SortBy",
    "SortDescending",
    "NameContains",
    "FleetId",
    "PrimaryLanguage",
    "CurrentBranchContains",
    "OverallStatus",
    "DependencyStatus",
    "TestInfraStatus",
    "IsDirty",
    "HasCiConfig",
    "Divergence",
    "MinBranchCount",
    "MaxBranchCount",
    "LastCommitAfterUtc",
    "LastCommitBeforeUtc",
    "IncludeInactive",
    "MaxResults",
    "Skip",
    "ContinuationToken",
)


@_attrs_define
class VesselHealthEnumerateRequest:
    """
    Attributes:
        sort_by (VesselHealthSortEnum | Unset):
        sort_descending (bool | Unset):
        name_contains (None | str | Unset):
        fleet_id (None | str | Unset):
        primary_language (None | str | Unset):
        current_branch_contains (None | str | Unset):
        overall_status (list[VesselHealthStatusEnum] | Unset):
        dependency_status (list[VesselHealthStatusEnum] | Unset):
        test_infra_status (list[VesselHealthStatusEnum] | Unset):
        is_dirty (bool | None | Unset):
        has_ci_config (bool | None | Unset):
        divergence (None | Unset | VesselDivergenceFilterEnum):
        min_branch_count (int | None | Unset):
        max_branch_count (int | None | Unset):
        last_commit_after_utc (datetime.datetime | None | Unset):
        last_commit_before_utc (datetime.datetime | None | Unset):
        include_inactive (bool | Unset):
        max_results (int | None | Unset):
        skip (int | None | Unset):
        continuation_token (None | str | Unset):
    """

    sort_by: VesselHealthSortEnum | Unset = UNSET
    sort_descending: bool | Unset = UNSET
    name_contains: None | str | Unset = UNSET
    fleet_id: None | str | Unset = UNSET
    primary_language: None | str | Unset = UNSET
    current_branch_contains: None | str | Unset = UNSET
    overall_status: list[VesselHealthStatusEnum] | Unset = UNSET
    dependency_status: list[VesselHealthStatusEnum] | Unset = UNSET
    test_infra_status: list[VesselHealthStatusEnum] | Unset = UNSET
    is_dirty: bool | None | Unset = UNSET
    has_ci_config: bool | None | Unset = UNSET
    divergence: None | Unset | VesselDivergenceFilterEnum = UNSET
    min_branch_count: int | None | Unset = UNSET
    max_branch_count: int | None | Unset = UNSET
    last_commit_after_utc: datetime.datetime | None | Unset = UNSET
    last_commit_before_utc: datetime.datetime | None | Unset = UNSET
    include_inactive: bool | Unset = UNSET
    max_results: int | None | Unset = UNSET
    skip: int | None | Unset = UNSET
    continuation_token: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        sort_by: str | Unset = UNSET
        if not isinstance(self.sort_by, Unset):
            sort_by = self.sort_by.value

        sort_descending = self.sort_descending

        name_contains: None | str | Unset
        if isinstance(self.name_contains, Unset):
            name_contains = UNSET
        else:
            name_contains = self.name_contains

        fleet_id: None | str | Unset
        if isinstance(self.fleet_id, Unset):
            fleet_id = UNSET
        else:
            fleet_id = self.fleet_id

        primary_language: None | str | Unset
        if isinstance(self.primary_language, Unset):
            primary_language = UNSET
        else:
            primary_language = self.primary_language

        current_branch_contains: None | str | Unset
        if isinstance(self.current_branch_contains, Unset):
            current_branch_contains = UNSET
        else:
            current_branch_contains = self.current_branch_contains

        overall_status: list[str] | Unset = UNSET
        if not isinstance(self.overall_status, Unset):
            overall_status = []
            for overall_status_item_data in self.overall_status:
                overall_status_item = overall_status_item_data.value
                overall_status.append(overall_status_item)

        dependency_status: list[str] | Unset = UNSET
        if not isinstance(self.dependency_status, Unset):
            dependency_status = []
            for dependency_status_item_data in self.dependency_status:
                dependency_status_item = dependency_status_item_data.value
                dependency_status.append(dependency_status_item)

        test_infra_status: list[str] | Unset = UNSET
        if not isinstance(self.test_infra_status, Unset):
            test_infra_status = []
            for test_infra_status_item_data in self.test_infra_status:
                test_infra_status_item = test_infra_status_item_data.value
                test_infra_status.append(test_infra_status_item)

        is_dirty: bool | None | Unset
        if isinstance(self.is_dirty, Unset):
            is_dirty = UNSET
        else:
            is_dirty = self.is_dirty

        has_ci_config: bool | None | Unset
        if isinstance(self.has_ci_config, Unset):
            has_ci_config = UNSET
        else:
            has_ci_config = self.has_ci_config

        divergence: None | str | Unset
        if isinstance(self.divergence, Unset):
            divergence = UNSET
        elif isinstance(self.divergence, VesselDivergenceFilterEnum):
            divergence = self.divergence.value
        else:
            divergence = self.divergence

        min_branch_count: int | None | Unset
        if isinstance(self.min_branch_count, Unset):
            min_branch_count = UNSET
        else:
            min_branch_count = self.min_branch_count

        max_branch_count: int | None | Unset
        if isinstance(self.max_branch_count, Unset):
            max_branch_count = UNSET
        else:
            max_branch_count = self.max_branch_count

        last_commit_after_utc: None | str | Unset
        if isinstance(self.last_commit_after_utc, Unset):
            last_commit_after_utc = UNSET
        elif isinstance(self.last_commit_after_utc, datetime.datetime):
            last_commit_after_utc = utc_text(self.last_commit_after_utc)
        else:
            last_commit_after_utc = self.last_commit_after_utc

        last_commit_before_utc: None | str | Unset
        if isinstance(self.last_commit_before_utc, Unset):
            last_commit_before_utc = UNSET
        elif isinstance(self.last_commit_before_utc, datetime.datetime):
            last_commit_before_utc = utc_text(self.last_commit_before_utc)
        else:
            last_commit_before_utc = self.last_commit_before_utc

        include_inactive = self.include_inactive

        max_results: int | None | Unset
        if isinstance(self.max_results, Unset):
            max_results = UNSET
        else:
            max_results = self.max_results

        skip: int | None | Unset
        if isinstance(self.skip, Unset):
            skip = UNSET
        else:
            skip = self.skip

        continuation_token: None | str | Unset
        if isinstance(self.continuation_token, Unset):
            continuation_token = UNSET
        else:
            continuation_token = self.continuation_token

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if sort_by is not UNSET:
            field_dict["SortBy"] = sort_by
        if sort_descending is not UNSET:
            field_dict["SortDescending"] = sort_descending
        if name_contains is not UNSET:
            field_dict["NameContains"] = name_contains
        if fleet_id is not UNSET:
            field_dict["FleetId"] = fleet_id
        if primary_language is not UNSET:
            field_dict["PrimaryLanguage"] = primary_language
        if current_branch_contains is not UNSET:
            field_dict["CurrentBranchContains"] = current_branch_contains
        if overall_status is not UNSET:
            field_dict["OverallStatus"] = overall_status
        if dependency_status is not UNSET:
            field_dict["DependencyStatus"] = dependency_status
        if test_infra_status is not UNSET:
            field_dict["TestInfraStatus"] = test_infra_status
        if is_dirty is not UNSET:
            field_dict["IsDirty"] = is_dirty
        if has_ci_config is not UNSET:
            field_dict["HasCiConfig"] = has_ci_config
        if divergence is not UNSET:
            field_dict["Divergence"] = divergence
        if min_branch_count is not UNSET:
            field_dict["MinBranchCount"] = min_branch_count
        if max_branch_count is not UNSET:
            field_dict["MaxBranchCount"] = max_branch_count
        if last_commit_after_utc is not UNSET:
            field_dict["LastCommitAfterUtc"] = last_commit_after_utc
        if last_commit_before_utc is not UNSET:
            field_dict["LastCommitBeforeUtc"] = last_commit_before_utc
        if include_inactive is not UNSET:
            field_dict["IncludeInactive"] = include_inactive
        if max_results is not UNSET:
            field_dict["MaxResults"] = max_results
        if skip is not UNSET:
            field_dict["Skip"] = skip
        if continuation_token is not UNSET:
            field_dict["ContinuationToken"] = continuation_token

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _sort_by = d.pop("SortBy", UNSET)
        sort_by: VesselHealthSortEnum | Unset
        if isinstance(_sort_by, Unset):
            sort_by = UNSET
        else:
            sort_by = VesselHealthSortEnum(_sort_by)

        sort_descending = d.pop("SortDescending", UNSET)

        def _parse_name_contains(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name_contains = _parse_name_contains(d.pop("NameContains", UNSET))

        def _parse_fleet_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fleet_id = _parse_fleet_id(d.pop("FleetId", UNSET))

        def _parse_primary_language(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        primary_language = _parse_primary_language(d.pop("PrimaryLanguage", UNSET))

        def _parse_current_branch_contains(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        current_branch_contains = _parse_current_branch_contains(d.pop("CurrentBranchContains", UNSET))

        _overall_status = d.pop("OverallStatus", UNSET)
        overall_status: list[VesselHealthStatusEnum] | Unset = UNSET
        if _overall_status is not UNSET:
            overall_status = []
            for overall_status_item_data in _overall_status:
                overall_status_item = VesselHealthStatusEnum(overall_status_item_data)

                overall_status.append(overall_status_item)

        _dependency_status = d.pop("DependencyStatus", UNSET)
        dependency_status: list[VesselHealthStatusEnum] | Unset = UNSET
        if _dependency_status is not UNSET:
            dependency_status = []
            for dependency_status_item_data in _dependency_status:
                dependency_status_item = VesselHealthStatusEnum(dependency_status_item_data)

                dependency_status.append(dependency_status_item)

        _test_infra_status = d.pop("TestInfraStatus", UNSET)
        test_infra_status: list[VesselHealthStatusEnum] | Unset = UNSET
        if _test_infra_status is not UNSET:
            test_infra_status = []
            for test_infra_status_item_data in _test_infra_status:
                test_infra_status_item = VesselHealthStatusEnum(test_infra_status_item_data)

                test_infra_status.append(test_infra_status_item)

        def _parse_is_dirty(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        is_dirty = _parse_is_dirty(d.pop("IsDirty", UNSET))

        def _parse_has_ci_config(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        has_ci_config = _parse_has_ci_config(d.pop("HasCiConfig", UNSET))

        def _parse_divergence(data: object) -> None | Unset | VesselDivergenceFilterEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                divergence_type_0 = VesselDivergenceFilterEnum(data)

                return divergence_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | VesselDivergenceFilterEnum, data)

        divergence = _parse_divergence(d.pop("Divergence", UNSET))

        def _parse_min_branch_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        min_branch_count = _parse_min_branch_count(d.pop("MinBranchCount", UNSET))

        def _parse_max_branch_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_branch_count = _parse_max_branch_count(d.pop("MaxBranchCount", UNSET))

        def _parse_last_commit_after_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_commit_after_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_commit_after_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_commit_after_utc = _parse_last_commit_after_utc(d.pop("LastCommitAfterUtc", UNSET))

        def _parse_last_commit_before_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_commit_before_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_commit_before_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_commit_before_utc = _parse_last_commit_before_utc(d.pop("LastCommitBeforeUtc", UNSET))

        include_inactive = d.pop("IncludeInactive", UNSET)

        def _parse_max_results(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_results = _parse_max_results(d.pop("MaxResults", UNSET))

        def _parse_skip(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        skip = _parse_skip(d.pop("Skip", UNSET))

        def _parse_continuation_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        continuation_token = _parse_continuation_token(d.pop("ContinuationToken", UNSET))

        vessel_health_enumerate_request = cls(
            sort_by=sort_by,
            sort_descending=sort_descending,
            name_contains=name_contains,
            fleet_id=fleet_id,
            primary_language=primary_language,
            current_branch_contains=current_branch_contains,
            overall_status=overall_status,
            dependency_status=dependency_status,
            test_infra_status=test_infra_status,
            is_dirty=is_dirty,
            has_ci_config=has_ci_config,
            divergence=divergence,
            min_branch_count=min_branch_count,
            max_branch_count=max_branch_count,
            last_commit_after_utc=last_commit_after_utc,
            last_commit_before_utc=last_commit_before_utc,
            include_inactive=include_inactive,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        )

        vessel_health_enumerate_request.additional_properties = d
        return vessel_health_enumerate_request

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
