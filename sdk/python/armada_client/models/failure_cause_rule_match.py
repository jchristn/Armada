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

T = TypeVar("T", bound="FailureCauseRuleMatch")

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
class FailureCauseRuleMatch:
    """
    Attributes:
        employees (list[str]):
        runtimes (list[AgentRuntimeEnum]):
        failure_kinds (list[MissionFailureKindEnum]):
        runtime_failure_kinds (list[RuntimeFailureKindEnum]):
        stage_check_statuses (list[StageCheckStatusEnum]):
        stage_check_reasons (list[StageCheckReasonEnum]):
        dispositions (list[StageDispositionEnum]):
        text_pattern (None | str | Unset):
    """

    employees: list[str]
    runtimes: list[AgentRuntimeEnum]
    failure_kinds: list[MissionFailureKindEnum]
    runtime_failure_kinds: list[RuntimeFailureKindEnum]
    stage_check_statuses: list[StageCheckStatusEnum]
    stage_check_reasons: list[StageCheckReasonEnum]
    dispositions: list[StageDispositionEnum]
    text_pattern: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employees = self.employees

        runtimes = []
        for runtimes_item_data in self.runtimes:
            runtimes_item = runtimes_item_data.value
            runtimes.append(runtimes_item)

        failure_kinds = []
        for failure_kinds_item_data in self.failure_kinds:
            failure_kinds_item = failure_kinds_item_data.value
            failure_kinds.append(failure_kinds_item)

        runtime_failure_kinds = []
        for runtime_failure_kinds_item_data in self.runtime_failure_kinds:
            runtime_failure_kinds_item = runtime_failure_kinds_item_data.value
            runtime_failure_kinds.append(runtime_failure_kinds_item)

        stage_check_statuses = []
        for stage_check_statuses_item_data in self.stage_check_statuses:
            stage_check_statuses_item = stage_check_statuses_item_data.value
            stage_check_statuses.append(stage_check_statuses_item)

        stage_check_reasons = []
        for stage_check_reasons_item_data in self.stage_check_reasons:
            stage_check_reasons_item = stage_check_reasons_item_data.value
            stage_check_reasons.append(stage_check_reasons_item)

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
        field_dict.update(
            {
                "Employees": employees,
                "Runtimes": runtimes,
                "FailureKinds": failure_kinds,
                "RuntimeFailureKinds": runtime_failure_kinds,
                "StageCheckStatuses": stage_check_statuses,
                "StageCheckReasons": stage_check_reasons,
                "Dispositions": dispositions,
            }
        )
        if text_pattern is not UNSET:
            field_dict["TextPattern"] = text_pattern

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employees = cast(list[str], d.pop("Employees"))

        runtimes = []
        _runtimes = d.pop("Runtimes")
        for runtimes_item_data in _runtimes:
            runtimes_item = AgentRuntimeEnum(runtimes_item_data)

            runtimes.append(runtimes_item)

        failure_kinds = []
        _failure_kinds = d.pop("FailureKinds")
        for failure_kinds_item_data in _failure_kinds:
            failure_kinds_item = MissionFailureKindEnum(failure_kinds_item_data)

            failure_kinds.append(failure_kinds_item)

        runtime_failure_kinds = []
        _runtime_failure_kinds = d.pop("RuntimeFailureKinds")
        for runtime_failure_kinds_item_data in _runtime_failure_kinds:
            runtime_failure_kinds_item = RuntimeFailureKindEnum(runtime_failure_kinds_item_data)

            runtime_failure_kinds.append(runtime_failure_kinds_item)

        stage_check_statuses = []
        _stage_check_statuses = d.pop("StageCheckStatuses")
        for stage_check_statuses_item_data in _stage_check_statuses:
            stage_check_statuses_item = StageCheckStatusEnum(stage_check_statuses_item_data)

            stage_check_statuses.append(stage_check_statuses_item)

        stage_check_reasons = []
        _stage_check_reasons = d.pop("StageCheckReasons")
        for stage_check_reasons_item_data in _stage_check_reasons:
            stage_check_reasons_item = StageCheckReasonEnum(stage_check_reasons_item_data)

            stage_check_reasons.append(stage_check_reasons_item)

        dispositions = []
        _dispositions = d.pop("Dispositions")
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

        failure_cause_rule_match = cls(
            employees=employees,
            runtimes=runtimes,
            failure_kinds=failure_kinds,
            runtime_failure_kinds=runtime_failure_kinds,
            stage_check_statuses=stage_check_statuses,
            stage_check_reasons=stage_check_reasons,
            dispositions=dispositions,
            text_pattern=text_pattern,
        )

        failure_cause_rule_match.additional_properties = d
        return failure_cause_rule_match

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
