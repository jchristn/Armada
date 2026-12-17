from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.vessel_health_criterion_enum import VesselHealthCriterionEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.repository_health_thresholds_input import RepositoryHealthThresholdsInput


T = TypeVar("T", bound="RepositoryHealthSettingsInput")

_WIRE_NAMES = camel_names(
    "IntervalMinutes",
    "MaxConcurrency",
    "FetchBeforeEvaluate",
    "DependencyMaxAgeHours",
    "DependencyCommandTimeoutSeconds",
    "StaleBranchDays",
    "MissionWindowDays",
    "ScoredCriteria",
    "Thresholds",
)


@_attrs_define
class RepositoryHealthSettingsInput:
    """
    Attributes:
        interval_minutes (int | Unset):
        max_concurrency (int | Unset):
        fetch_before_evaluate (bool | Unset):
        dependency_max_age_hours (int | Unset):
        dependency_command_timeout_seconds (int | Unset):
        stale_branch_days (int | Unset):
        mission_window_days (int | Unset):
        scored_criteria (list[VesselHealthCriterionEnum] | Unset):
        thresholds (RepositoryHealthThresholdsInput | Unset):
    """

    interval_minutes: int | Unset = UNSET
    max_concurrency: int | Unset = UNSET
    fetch_before_evaluate: bool | Unset = UNSET
    dependency_max_age_hours: int | Unset = UNSET
    dependency_command_timeout_seconds: int | Unset = UNSET
    stale_branch_days: int | Unset = UNSET
    mission_window_days: int | Unset = UNSET
    scored_criteria: list[VesselHealthCriterionEnum] | Unset = UNSET
    thresholds: RepositoryHealthThresholdsInput | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        interval_minutes = self.interval_minutes

        max_concurrency = self.max_concurrency

        fetch_before_evaluate = self.fetch_before_evaluate

        dependency_max_age_hours = self.dependency_max_age_hours

        dependency_command_timeout_seconds = self.dependency_command_timeout_seconds

        stale_branch_days = self.stale_branch_days

        mission_window_days = self.mission_window_days

        scored_criteria: list[str] | Unset = UNSET
        if not isinstance(self.scored_criteria, Unset):
            scored_criteria = []
            for scored_criteria_item_data in self.scored_criteria:
                scored_criteria_item = scored_criteria_item_data.value
                scored_criteria.append(scored_criteria_item)

        thresholds: dict[str, Any] | Unset = UNSET
        if not isinstance(self.thresholds, Unset):
            thresholds = self.thresholds.to_dict()

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if interval_minutes is not UNSET:
            field_dict["IntervalMinutes"] = interval_minutes
        if max_concurrency is not UNSET:
            field_dict["MaxConcurrency"] = max_concurrency
        if fetch_before_evaluate is not UNSET:
            field_dict["FetchBeforeEvaluate"] = fetch_before_evaluate
        if dependency_max_age_hours is not UNSET:
            field_dict["DependencyMaxAgeHours"] = dependency_max_age_hours
        if dependency_command_timeout_seconds is not UNSET:
            field_dict["DependencyCommandTimeoutSeconds"] = dependency_command_timeout_seconds
        if stale_branch_days is not UNSET:
            field_dict["StaleBranchDays"] = stale_branch_days
        if mission_window_days is not UNSET:
            field_dict["MissionWindowDays"] = mission_window_days
        if scored_criteria is not UNSET:
            field_dict["ScoredCriteria"] = scored_criteria
        if thresholds is not UNSET:
            field_dict["Thresholds"] = thresholds

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.repository_health_thresholds_input import RepositoryHealthThresholdsInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        interval_minutes = d.pop("IntervalMinutes", UNSET)

        max_concurrency = d.pop("MaxConcurrency", UNSET)

        fetch_before_evaluate = d.pop("FetchBeforeEvaluate", UNSET)

        dependency_max_age_hours = d.pop("DependencyMaxAgeHours", UNSET)

        dependency_command_timeout_seconds = d.pop("DependencyCommandTimeoutSeconds", UNSET)

        stale_branch_days = d.pop("StaleBranchDays", UNSET)

        mission_window_days = d.pop("MissionWindowDays", UNSET)

        _scored_criteria = d.pop("ScoredCriteria", UNSET)
        scored_criteria: list[VesselHealthCriterionEnum] | Unset = UNSET
        if _scored_criteria is not UNSET:
            scored_criteria = []
            for scored_criteria_item_data in _scored_criteria:
                scored_criteria_item = VesselHealthCriterionEnum(scored_criteria_item_data)

                scored_criteria.append(scored_criteria_item)

        _thresholds = d.pop("Thresholds", UNSET)
        thresholds: RepositoryHealthThresholdsInput | Unset
        if isinstance(_thresholds, Unset):
            thresholds = UNSET
        else:
            thresholds = RepositoryHealthThresholdsInput.from_dict(_thresholds)

        repository_health_settings_input = cls(
            interval_minutes=interval_minutes,
            max_concurrency=max_concurrency,
            fetch_before_evaluate=fetch_before_evaluate,
            dependency_max_age_hours=dependency_max_age_hours,
            dependency_command_timeout_seconds=dependency_command_timeout_seconds,
            stale_branch_days=stale_branch_days,
            mission_window_days=mission_window_days,
            scored_criteria=scored_criteria,
            thresholds=thresholds,
        )

        repository_health_settings_input.additional_properties = d
        return repository_health_settings_input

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
