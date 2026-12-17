from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RepositoryHealthThresholdsInput")

_WIRE_NAMES = camel_names(
    "BehindWarn",
    "BehindFail",
    "StaleBranchWarn",
    "StaleBranchFail",
    "MissionFailureWarn",
    "MissionFailureFail",
)


@_attrs_define
class RepositoryHealthThresholdsInput:
    """
    Attributes:
        behind_warn (int | Unset):
        behind_fail (int | Unset):
        stale_branch_warn (int | Unset):
        stale_branch_fail (int | Unset):
        mission_failure_warn (int | Unset):
        mission_failure_fail (int | Unset):
    """

    behind_warn: int | Unset = UNSET
    behind_fail: int | Unset = UNSET
    stale_branch_warn: int | Unset = UNSET
    stale_branch_fail: int | Unset = UNSET
    mission_failure_warn: int | Unset = UNSET
    mission_failure_fail: int | Unset = UNSET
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
        field_dict.update({})
        if behind_warn is not UNSET:
            field_dict["BehindWarn"] = behind_warn
        if behind_fail is not UNSET:
            field_dict["BehindFail"] = behind_fail
        if stale_branch_warn is not UNSET:
            field_dict["StaleBranchWarn"] = stale_branch_warn
        if stale_branch_fail is not UNSET:
            field_dict["StaleBranchFail"] = stale_branch_fail
        if mission_failure_warn is not UNSET:
            field_dict["MissionFailureWarn"] = mission_failure_warn
        if mission_failure_fail is not UNSET:
            field_dict["MissionFailureFail"] = mission_failure_fail

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        behind_warn = d.pop("BehindWarn", UNSET)

        behind_fail = d.pop("BehindFail", UNSET)

        stale_branch_warn = d.pop("StaleBranchWarn", UNSET)

        stale_branch_fail = d.pop("StaleBranchFail", UNSET)

        mission_failure_warn = d.pop("MissionFailureWarn", UNSET)

        mission_failure_fail = d.pop("MissionFailureFail", UNSET)

        repository_health_thresholds_input = cls(
            behind_warn=behind_warn,
            behind_fail=behind_fail,
            stale_branch_warn=stale_branch_warn,
            stale_branch_fail=stale_branch_fail,
            mission_failure_warn=mission_failure_warn,
            mission_failure_fail=mission_failure_fail,
        )

        repository_health_thresholds_input.additional_properties = d
        return repository_health_thresholds_input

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
