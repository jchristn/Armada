from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="EmployeeTrackRecord")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "Duty",
    "ProfileKey",
    "TenantId",
    "SampleCount",
    "SuccessCount",
    "NoOpCount",
    "ToolValidCount",
    "RepairCount",
    "JudgedCount",
    "JudgePassCount",
    "SampleWeight",
    "SuccessWeight",
    "NoOpWeight",
    "ToolValidWeight",
    "RepairWeight",
    "JudgedWeight",
    "JudgePassWeight",
    "HalfLifeDays",
    "WeightedAtUtc",
    "FirstOutcomeUtc",
    "LastOutcomeUtc",
    "CaptainId",
    "RevisionId",
    "Model",
)


@_attrs_define
class EmployeeTrackRecord:
    """
    Attributes:
        employee_id (str):
        duty (DutyEnum):
        profile_key (str):
        tenant_id (str):
        sample_count (int):
        success_count (int):
        no_op_count (int):
        tool_valid_count (int):
        repair_count (int):
        judged_count (int):
        judge_pass_count (int):
        sample_weight (float):
        success_weight (float):
        no_op_weight (float):
        tool_valid_weight (float):
        repair_weight (float):
        judged_weight (float):
        judge_pass_weight (float):
        half_life_days (int):
        weighted_at_utc (datetime.datetime):
        first_outcome_utc (datetime.datetime):
        last_outcome_utc (datetime.datetime):
        captain_id (None | str | Unset):
        revision_id (None | str | Unset):
        model (None | str | Unset):
    """

    employee_id: str
    duty: DutyEnum
    profile_key: str
    tenant_id: str
    sample_count: int
    success_count: int
    no_op_count: int
    tool_valid_count: int
    repair_count: int
    judged_count: int
    judge_pass_count: int
    sample_weight: float
    success_weight: float
    no_op_weight: float
    tool_valid_weight: float
    repair_weight: float
    judged_weight: float
    judge_pass_weight: float
    half_life_days: int
    weighted_at_utc: datetime.datetime
    first_outcome_utc: datetime.datetime
    last_outcome_utc: datetime.datetime
    captain_id: None | str | Unset = UNSET
    revision_id: None | str | Unset = UNSET
    model: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        duty = self.duty.value

        profile_key = self.profile_key

        tenant_id = self.tenant_id

        sample_count = self.sample_count

        success_count = self.success_count

        no_op_count = self.no_op_count

        tool_valid_count = self.tool_valid_count

        repair_count = self.repair_count

        judged_count = self.judged_count

        judge_pass_count = self.judge_pass_count

        sample_weight = self.sample_weight

        success_weight = self.success_weight

        no_op_weight = self.no_op_weight

        tool_valid_weight = self.tool_valid_weight

        repair_weight = self.repair_weight

        judged_weight = self.judged_weight

        judge_pass_weight = self.judge_pass_weight

        half_life_days = self.half_life_days

        weighted_at_utc = utc_text(self.weighted_at_utc)

        first_outcome_utc = utc_text(self.first_outcome_utc)

        last_outcome_utc = utc_text(self.last_outcome_utc)

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        revision_id: None | str | Unset
        if isinstance(self.revision_id, Unset):
            revision_id = UNSET
        else:
            revision_id = self.revision_id

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "Duty": duty,
                "ProfileKey": profile_key,
                "TenantId": tenant_id,
                "SampleCount": sample_count,
                "SuccessCount": success_count,
                "NoOpCount": no_op_count,
                "ToolValidCount": tool_valid_count,
                "RepairCount": repair_count,
                "JudgedCount": judged_count,
                "JudgePassCount": judge_pass_count,
                "SampleWeight": sample_weight,
                "SuccessWeight": success_weight,
                "NoOpWeight": no_op_weight,
                "ToolValidWeight": tool_valid_weight,
                "RepairWeight": repair_weight,
                "JudgedWeight": judged_weight,
                "JudgePassWeight": judge_pass_weight,
                "HalfLifeDays": half_life_days,
                "WeightedAtUtc": weighted_at_utc,
                "FirstOutcomeUtc": first_outcome_utc,
                "LastOutcomeUtc": last_outcome_utc,
            }
        )
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if revision_id is not UNSET:
            field_dict["RevisionId"] = revision_id
        if model is not UNSET:
            field_dict["Model"] = model

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        duty = DutyEnum(d.pop("Duty"))

        profile_key = d.pop("ProfileKey")

        tenant_id = d.pop("TenantId")

        sample_count = d.pop("SampleCount")

        success_count = d.pop("SuccessCount")

        no_op_count = d.pop("NoOpCount")

        tool_valid_count = d.pop("ToolValidCount")

        repair_count = d.pop("RepairCount")

        judged_count = d.pop("JudgedCount")

        judge_pass_count = d.pop("JudgePassCount")

        sample_weight = d.pop("SampleWeight")

        success_weight = d.pop("SuccessWeight")

        no_op_weight = d.pop("NoOpWeight")

        tool_valid_weight = d.pop("ToolValidWeight")

        repair_weight = d.pop("RepairWeight")

        judged_weight = d.pop("JudgedWeight")

        judge_pass_weight = d.pop("JudgePassWeight")

        half_life_days = d.pop("HalfLifeDays")

        weighted_at_utc = datetime.datetime.fromisoformat(d.pop("WeightedAtUtc"))

        first_outcome_utc = datetime.datetime.fromisoformat(d.pop("FirstOutcomeUtc"))

        last_outcome_utc = datetime.datetime.fromisoformat(d.pop("LastOutcomeUtc"))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_revision_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        revision_id = _parse_revision_id(d.pop("RevisionId", UNSET))

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("Model", UNSET))

        employee_track_record = cls(
            employee_id=employee_id,
            duty=duty,
            profile_key=profile_key,
            tenant_id=tenant_id,
            sample_count=sample_count,
            success_count=success_count,
            no_op_count=no_op_count,
            tool_valid_count=tool_valid_count,
            repair_count=repair_count,
            judged_count=judged_count,
            judge_pass_count=judge_pass_count,
            sample_weight=sample_weight,
            success_weight=success_weight,
            no_op_weight=no_op_weight,
            tool_valid_weight=tool_valid_weight,
            repair_weight=repair_weight,
            judged_weight=judged_weight,
            judge_pass_weight=judge_pass_weight,
            half_life_days=half_life_days,
            weighted_at_utc=weighted_at_utc,
            first_outcome_utc=first_outcome_utc,
            last_outcome_utc=last_outcome_utc,
            captain_id=captain_id,
            revision_id=revision_id,
            model=model,
        )

        employee_track_record.additional_properties = d
        return employee_track_record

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
