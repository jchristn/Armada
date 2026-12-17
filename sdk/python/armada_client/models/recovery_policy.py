from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RecoveryPolicy")

_WIRE_NAMES = camel_names(
    "MaxResumes",
    "UnclassifiedResumes",
    "TransientGraceMinutes",
    "JudgeReworkRounds",
    "OutputRepairAttempts",
    "TierUpAfterResumes",
    "ModelProfileId",
)


@_attrs_define
class RecoveryPolicy:
    """
    Attributes:
        max_resumes (int):
        unclassified_resumes (int):
        transient_grace_minutes (int):
        judge_rework_rounds (int):
        output_repair_attempts (int):
        tier_up_after_resumes (int):
        model_profile_id (None | str | Unset):
    """

    max_resumes: int
    unclassified_resumes: int
    transient_grace_minutes: int
    judge_rework_rounds: int
    output_repair_attempts: int
    tier_up_after_resumes: int
    model_profile_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        max_resumes = self.max_resumes

        unclassified_resumes = self.unclassified_resumes

        transient_grace_minutes = self.transient_grace_minutes

        judge_rework_rounds = self.judge_rework_rounds

        output_repair_attempts = self.output_repair_attempts

        tier_up_after_resumes = self.tier_up_after_resumes

        model_profile_id: None | str | Unset
        if isinstance(self.model_profile_id, Unset):
            model_profile_id = UNSET
        else:
            model_profile_id = self.model_profile_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "MaxResumes": max_resumes,
                "UnclassifiedResumes": unclassified_resumes,
                "TransientGraceMinutes": transient_grace_minutes,
                "JudgeReworkRounds": judge_rework_rounds,
                "OutputRepairAttempts": output_repair_attempts,
                "TierUpAfterResumes": tier_up_after_resumes,
            }
        )
        if model_profile_id is not UNSET:
            field_dict["ModelProfileId"] = model_profile_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        max_resumes = d.pop("MaxResumes")

        unclassified_resumes = d.pop("UnclassifiedResumes")

        transient_grace_minutes = d.pop("TransientGraceMinutes")

        judge_rework_rounds = d.pop("JudgeReworkRounds")

        output_repair_attempts = d.pop("OutputRepairAttempts")

        tier_up_after_resumes = d.pop("TierUpAfterResumes")

        def _parse_model_profile_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model_profile_id = _parse_model_profile_id(d.pop("ModelProfileId", UNSET))

        recovery_policy = cls(
            max_resumes=max_resumes,
            unclassified_resumes=unclassified_resumes,
            transient_grace_minutes=transient_grace_minutes,
            judge_rework_rounds=judge_rework_rounds,
            output_repair_attempts=output_repair_attempts,
            tier_up_after_resumes=tier_up_after_resumes,
            model_profile_id=model_profile_id,
        )

        recovery_policy.additional_properties = d
        return recovery_policy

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
