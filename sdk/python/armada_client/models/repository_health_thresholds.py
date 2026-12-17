from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="RepositoryHealthThresholds")

_WIRE_NAMES = camel_names(
    "BehindWarn",
    "BehindFail",
    "StaleBranchWarn",
    "StaleBranchFail",
    "MissionFailureWarn",
    "MissionFailureFail",
)


@_attrs_define
class RepositoryHealthThresholds:
    """
    Attributes:
        behind_warn (int):
        behind_fail (int):
        stale_branch_warn (int):
        stale_branch_fail (int):
        mission_failure_warn (int):
        mission_failure_fail (int):
    """

    behind_warn: int
    behind_fail: int
    stale_branch_warn: int
    stale_branch_fail: int
    mission_failure_warn: int
    mission_failure_fail: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        behind_warn = self.behind_warn

        behind_fail = self.behind_fail

        stale_branch_warn = self.stale_branch_warn

        stale_branch_fail = self.stale_branch_fail

        mission_failure_warn = self.mission_failure_warn

        mission_failure_fail = self.mission_failure_fail

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "BehindWarn": behind_warn,
                "BehindFail": behind_fail,
                "StaleBranchWarn": stale_branch_warn,
                "StaleBranchFail": stale_branch_fail,
                "MissionFailureWarn": mission_failure_warn,
                "MissionFailureFail": mission_failure_fail,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        behind_warn = d.pop("BehindWarn")

        behind_fail = d.pop("BehindFail")

        stale_branch_warn = d.pop("StaleBranchWarn")

        stale_branch_fail = d.pop("StaleBranchFail")

        mission_failure_warn = d.pop("MissionFailureWarn")

        mission_failure_fail = d.pop("MissionFailureFail")

        repository_health_thresholds = cls(
            behind_warn=behind_warn,
            behind_fail=behind_fail,
            stale_branch_warn=stale_branch_warn,
            stale_branch_fail=stale_branch_fail,
            mission_failure_warn=mission_failure_warn,
            mission_failure_fail=mission_failure_fail,
        )

        repository_health_thresholds.additional_properties = d
        return repository_health_thresholds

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
