from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_runtime_enum import AgentRuntimeEnum
from ..models.mission_failure_kind_enum import MissionFailureKindEnum
from ..models.runtime_failure_kind_enum import RuntimeFailureKindEnum
from ..models.stage_check_reason_enum import StageCheckReasonEnum
from ..models.stage_check_status_enum import StageCheckStatusEnum
from ..models.stage_disposition_enum import StageDispositionEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="FailureCauseRuleMatchInput")

_WIRE_NAMES = camel_names(
    "Employees",
    "Runtimes",
    "FailureKinds",
    "RuntimeFailureKinds",
    "StageCheckStatuses",
    "StageCheckReasons",
    "Dispositions",
    "TextPattern",
)


@_attrs_define
class FailureCauseRuleMatchInput:
    """
    Attributes:
        employees (list[str] | Unset):
        runtimes (list[AgentRuntimeEnum] | Unset):
        failure_kinds (list[MissionFailureKindEnum] | Unset):
        runtime_failure_kinds (list[RuntimeFailureKindEnum] | Unset):
        stage_check_statuses (list[StageCheckStatusEnum] | Unset):
        stage_check_reasons (list[StageCheckReasonEnum] | Unset):
        dispositions (list[StageDispositionEnum] | Unset):
        text_pattern (None | str | Unset):
    """

    employees: list[str] | Unset = UNSET
    runtimes: list[AgentRuntimeEnum] | Unset = UNSET
    failure_kinds: list[MissionFailureKindEnum] | Unset = UNSET
    runtime_failure_kinds: list[RuntimeFailureKindEnum] | Unset = UNSET
    stage_check_statuses: list[StageCheckStatusEnum] | Unset = UNSET
    stage_check_reasons: list[StageCheckReasonEnum] | Unset = UNSET
    dispositions: list[StageDispositionEnum] | Unset = UNSET
    text_pattern: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employees: list[str] | Unset = UNSET
        if not isinstance(self.employees, Unset):
            employees = self.employees

        runtimes: list[str] | Unset = UNSET
        if not isinstance(self.runtimes, Unset):
            runtimes = []
            for runtimes_item_data in self.runtimes:
                runtimes_item = runtimes_item_data.value
                runtimes.append(runtimes_item)

        failure_kinds: list[str] | Unset = UNSET
        if not isinstance(self.failure_kinds, Unset):
            failure_kinds = []
            for failure_kinds_item_data in self.failure_kinds:
                failure_kinds_item = failure_kinds_item_data.value
                failure_kinds.append(failure_kinds_item)

        runtime_failure_kinds: list[str] | Unset = UNSET
        if not isinstance(self.runtime_failure_kinds, Unset):
            runtime_failure_kinds = []
            for runtime_failure_kinds_item_data in self.runtime_failure_kinds:
                runtime_failure_kinds_item = runtime_failure_kinds_item_data.value
                runtime_failure_kinds.append(runtime_failure_kinds_item)

        stage_check_statuses: list[str] | Unset = UNSET
        if not isinstance(self.stage_check_statuses, Unset):
            stage_check_statuses = []
            for stage_check_statuses_item_data in self.stage_check_statuses:
                stage_check_statuses_item = stage_check_statuses_item_data.value
                stage_check_statuses.append(stage_check_statuses_item)

        stage_check_reasons: list[str] | Unset = UNSET
        if not isinstance(self.stage_check_reasons, Unset):
            stage_check_reasons = []
            for stage_check_reasons_item_data in self.stage_check_reasons:
                stage_check_reasons_item = stage_check_reasons_item_data.value
                stage_check_reasons.append(stage_check_reasons_item)

        dispositions: list[str] | Unset = UNSET
        if not isinstance(self.dispositions, Unset):
            dispositions = []
            for dispositions_item_data in self.dispositions:
                dispositions_item = dispositions_item_data.value
                dispositions.append(dispositions_item)

        text_pattern: None | str | Unset
        if isinstance(self.text_pattern, Unset):
            text_pattern = UNSET
        else:
            text_pattern = self.text_pattern

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if employees is not UNSET:
            field_dict["Employees"] = employees
        if runtimes is not UNSET:
            field_dict["Runtimes"] = runtimes
        if failure_kinds is not UNSET:
            field_dict["FailureKinds"] = failure_kinds
        if runtime_failure_kinds is not UNSET:
            field_dict["RuntimeFailureKinds"] = runtime_failure_kinds
        if stage_check_statuses is not UNSET:
            field_dict["StageCheckStatuses"] = stage_check_statuses
        if stage_check_reasons is not UNSET:
            field_dict["StageCheckReasons"] = stage_check_reasons
        if dispositions is not UNSET:
            field_dict["Dispositions"] = dispositions
        if text_pattern is not UNSET:
            field_dict["TextPattern"] = text_pattern

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employees = cast(list[str], d.pop("Employees", UNSET))

        _runtimes = d.pop("Runtimes", UNSET)
        runtimes: list[AgentRuntimeEnum] | Unset = UNSET
        if _runtimes is not UNSET:
            runtimes = []
            for runtimes_item_data in _runtimes:
                runtimes_item = AgentRuntimeEnum(runtimes_item_data)

                runtimes.append(runtimes_item)

        _failure_kinds = d.pop("FailureKinds", UNSET)
        failure_kinds: list[MissionFailureKindEnum] | Unset = UNSET
        if _failure_kinds is not UNSET:
            failure_kinds = []
            for failure_kinds_item_data in _failure_kinds:
                failure_kinds_item = MissionFailureKindEnum(failure_kinds_item_data)

                failure_kinds.append(failure_kinds_item)

        _runtime_failure_kinds = d.pop("RuntimeFailureKinds", UNSET)
        runtime_failure_kinds: list[RuntimeFailureKindEnum] | Unset = UNSET
        if _runtime_failure_kinds is not UNSET:
            runtime_failure_kinds = []
            for runtime_failure_kinds_item_data in _runtime_failure_kinds:
                runtime_failure_kinds_item = RuntimeFailureKindEnum(runtime_failure_kinds_item_data)

                runtime_failure_kinds.append(runtime_failure_kinds_item)

        _stage_check_statuses = d.pop("StageCheckStatuses", UNSET)
        stage_check_statuses: list[StageCheckStatusEnum] | Unset = UNSET
        if _stage_check_statuses is not UNSET:
            stage_check_statuses = []
            for stage_check_statuses_item_data in _stage_check_statuses:
                stage_check_statuses_item = StageCheckStatusEnum(stage_check_statuses_item_data)

                stage_check_statuses.append(stage_check_statuses_item)

        _stage_check_reasons = d.pop("StageCheckReasons", UNSET)
        stage_check_reasons: list[StageCheckReasonEnum] | Unset = UNSET
        if _stage_check_reasons is not UNSET:
            stage_check_reasons = []
            for stage_check_reasons_item_data in _stage_check_reasons:
                stage_check_reasons_item = StageCheckReasonEnum(stage_check_reasons_item_data)

                stage_check_reasons.append(stage_check_reasons_item)

        _dispositions = d.pop("Dispositions", UNSET)
        dispositions: list[StageDispositionEnum] | Unset = UNSET
        if _dispositions is not UNSET:
            dispositions = []
            for dispositions_item_data in _dispositions:
                dispositions_item = StageDispositionEnum(dispositions_item_data)

                dispositions.append(dispositions_item)

        def _parse_text_pattern(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        text_pattern = _parse_text_pattern(d.pop("TextPattern", UNSET))

        failure_cause_rule_match_input = cls(
            employees=employees,
            runtimes=runtimes,
            failure_kinds=failure_kinds,
            runtime_failure_kinds=runtime_failure_kinds,
            stage_check_statuses=stage_check_statuses,
            stage_check_reasons=stage_check_reasons,
            dispositions=dispositions,
            text_pattern=text_pattern,
        )

        failure_cause_rule_match_input.additional_properties = d
        return failure_cause_rule_match_input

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
