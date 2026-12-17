from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.vessel_health_criterion_enum import VesselHealthCriterionEnum
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.repository_health_thresholds import RepositoryHealthThresholds


T = TypeVar("T", bound="RepositoryHealthSettings")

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
class RepositoryHealthSettings:
    """
    Attributes:
        interval_minutes (int):
        max_concurrency (int):
        fetch_before_evaluate (bool):
        dependency_max_age_hours (int):
        dependency_command_timeout_seconds (int):
        stale_branch_days (int):
        mission_window_days (int):
        scored_criteria (list[VesselHealthCriterionEnum]):
        thresholds (RepositoryHealthThresholds):
    """

    interval_minutes: int
    max_concurrency: int
    fetch_before_evaluate: bool
    dependency_max_age_hours: int
    dependency_command_timeout_seconds: int
    stale_branch_days: int
    mission_window_days: int
    scored_criteria: list[VesselHealthCriterionEnum]
    thresholds: RepositoryHealthThresholds
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        interval_minutes = self.interval_minutes

        max_concurrency = self.max_concurrency

        fetch_before_evaluate = self.fetch_before_evaluate

        dependency_max_age_hours = self.dependency_max_age_hours

        dependency_command_timeout_seconds = self.dependency_command_timeout_seconds

        stale_branch_days = self.stale_branch_days

        mission_window_days = self.mission_window_days

        scored_criteria = []
        for scored_criteria_item_data in self.scored_criteria:
            scored_criteria_item = scored_criteria_item_data.value
            scored_criteria.append(scored_criteria_item)

        thresholds = self.thresholds.to_dict()

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "IntervalMinutes": interval_minutes,
                "MaxConcurrency": max_concurrency,
                "FetchBeforeEvaluate": fetch_before_evaluate,
                "DependencyMaxAgeHours": dependency_max_age_hours,
                "DependencyCommandTimeoutSeconds": dependency_command_timeout_seconds,
                "StaleBranchDays": stale_branch_days,
                "MissionWindowDays": mission_window_days,
                "ScoredCriteria": scored_criteria,
                "Thresholds": thresholds,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.repository_health_thresholds import RepositoryHealthThresholds  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        interval_minutes = d.pop("IntervalMinutes")

        max_concurrency = d.pop("MaxConcurrency")

        fetch_before_evaluate = d.pop("FetchBeforeEvaluate")

        dependency_max_age_hours = d.pop("DependencyMaxAgeHours")

        dependency_command_timeout_seconds = d.pop("DependencyCommandTimeoutSeconds")

        stale_branch_days = d.pop("StaleBranchDays")

        mission_window_days = d.pop("MissionWindowDays")

        scored_criteria = []
        _scored_criteria = d.pop("ScoredCriteria")
        for scored_criteria_item_data in _scored_criteria:
            scored_criteria_item = VesselHealthCriterionEnum(scored_criteria_item_data)

            scored_criteria.append(scored_criteria_item)

        thresholds = RepositoryHealthThresholds.from_dict(d.pop("Thresholds"))

        repository_health_settings = cls(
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

        repository_health_settings.additional_properties = d
        return repository_health_settings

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
