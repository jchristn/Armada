from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ModelProfileRecoveryInput")

_WIRE_NAMES = camel_names(
    "MaxResumes",
    "UnclassifiedResumes",
    "TransientGraceMinutes",
    "JudgeReworkRounds",
    "OutputRepairAttempts",
    "TierUpAfterResumes",
)


@_attrs_define
class ModelProfileRecoveryInput:
    """
    Attributes:
        max_resumes (int | None | Unset):
        unclassified_resumes (int | None | Unset):
        transient_grace_minutes (int | None | Unset):
        judge_rework_rounds (int | None | Unset):
        output_repair_attempts (int | None | Unset):
        tier_up_after_resumes (int | None | Unset):
    """

    max_resumes: int | None | Unset = UNSET
    unclassified_resumes: int | None | Unset = UNSET
    transient_grace_minutes: int | None | Unset = UNSET
    judge_rework_rounds: int | None | Unset = UNSET
    output_repair_attempts: int | None | Unset = UNSET
    tier_up_after_resumes: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        max_resumes: int | None | Unset
        if isinstance(self.max_resumes, Unset):
            max_resumes = UNSET
        else:
            max_resumes = self.max_resumes

        unclassified_resumes: int | None | Unset
        if isinstance(self.unclassified_resumes, Unset):
            unclassified_resumes = UNSET
        else:
            unclassified_resumes = self.unclassified_resumes

        transient_grace_minutes: int | None | Unset
        if isinstance(self.transient_grace_minutes, Unset):
            transient_grace_minutes = UNSET
        else:
            transient_grace_minutes = self.transient_grace_minutes

        judge_rework_rounds: int | None | Unset
        if isinstance(self.judge_rework_rounds, Unset):
            judge_rework_rounds = UNSET
        else:
            judge_rework_rounds = self.judge_rework_rounds

        output_repair_attempts: int | None | Unset
        if isinstance(self.output_repair_attempts, Unset):
            output_repair_attempts = UNSET
        else:
            output_repair_attempts = self.output_repair_attempts

        tier_up_after_resumes: int | None | Unset
        if isinstance(self.tier_up_after_resumes, Unset):
            tier_up_after_resumes = UNSET
        else:
            tier_up_after_resumes = self.tier_up_after_resumes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if max_resumes is not UNSET:
            field_dict["MaxResumes"] = max_resumes
        if unclassified_resumes is not UNSET:
            field_dict["UnclassifiedResumes"] = unclassified_resumes
        if transient_grace_minutes is not UNSET:
            field_dict["TransientGraceMinutes"] = transient_grace_minutes
        if judge_rework_rounds is not UNSET:
            field_dict["JudgeReworkRounds"] = judge_rework_rounds
        if output_repair_attempts is not UNSET:
            field_dict["OutputRepairAttempts"] = output_repair_attempts
        if tier_up_after_resumes is not UNSET:
            field_dict["TierUpAfterResumes"] = tier_up_after_resumes

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_max_resumes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_resumes = _parse_max_resumes(d.pop("MaxResumes", UNSET))

        def _parse_unclassified_resumes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        unclassified_resumes = _parse_unclassified_resumes(d.pop("UnclassifiedResumes", UNSET))

        def _parse_transient_grace_minutes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        transient_grace_minutes = _parse_transient_grace_minutes(d.pop("TransientGraceMinutes", UNSET))

        def _parse_judge_rework_rounds(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        judge_rework_rounds = _parse_judge_rework_rounds(d.pop("JudgeReworkRounds", UNSET))

        def _parse_output_repair_attempts(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        output_repair_attempts = _parse_output_repair_attempts(d.pop("OutputRepairAttempts", UNSET))

        def _parse_tier_up_after_resumes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        tier_up_after_resumes = _parse_tier_up_after_resumes(d.pop("TierUpAfterResumes", UNSET))

        model_profile_recovery_input = cls(
            max_resumes=max_resumes,
            unclassified_resumes=unclassified_resumes,
            transient_grace_minutes=transient_grace_minutes,
            judge_rework_rounds=judge_rework_rounds,
            output_repair_attempts=output_repair_attempts,
            tier_up_after_resumes=tier_up_after_resumes,
        )

        model_profile_recovery_input.additional_properties = d
        return model_profile_recovery_input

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
