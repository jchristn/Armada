from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.duty_run_kind_enum import DutyRunKindEnum
from ..models.stage_submission_kind_enum import StageSubmissionKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="EmployeeDuty")

_WIRE_NAMES = camel_names(
    "Duty",
    "RequiredSections",
    "Tools",
    "Verifies",
    "RunsAs",
    "OutputContract",
)


@_attrs_define
class EmployeeDuty:
    """
    Attributes:
        duty (DutyEnum):
        required_sections (list[str]):
        tools (list[str]):
        verifies (bool):
        runs_as (DutyRunKindEnum):
        output_contract (None | StageSubmissionKindEnum | Unset):
    """

    duty: DutyEnum
    required_sections: list[str]
    tools: list[str]
    verifies: bool
    runs_as: DutyRunKindEnum
    output_contract: None | StageSubmissionKindEnum | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        duty = self.duty.value

        required_sections = self.required_sections

        tools = self.tools

        verifies = self.verifies

        runs_as = self.runs_as.value

        output_contract: None | str | Unset
        if isinstance(self.output_contract, Unset):
            output_contract = UNSET
        elif isinstance(self.output_contract, StageSubmissionKindEnum):
            output_contract = self.output_contract.value
        else:
            output_contract = self.output_contract

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Duty": duty,
                "RequiredSections": required_sections,
                "Tools": tools,
                "Verifies": verifies,
                "RunsAs": runs_as,
            }
        )
        if output_contract is not UNSET:
            field_dict["OutputContract"] = output_contract

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        duty = DutyEnum(d.pop("Duty"))

        required_sections = cast(list[str], d.pop("RequiredSections"))

        tools = cast(list[str], d.pop("Tools"))

        verifies = d.pop("Verifies")

        runs_as = DutyRunKindEnum(d.pop("RunsAs"))

        def _parse_output_contract(data: object) -> None | StageSubmissionKindEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                output_contract_type_0 = StageSubmissionKindEnum(data)

                return output_contract_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StageSubmissionKindEnum | Unset, data)

        output_contract = _parse_output_contract(d.pop("OutputContract", UNSET))

        employee_duty = cls(
            duty=duty,
            required_sections=required_sections,
            tools=tools,
            verifies=verifies,
            runs_as=runs_as,
            output_contract=output_contract,
        )

        employee_duty.additional_properties = d
        return employee_duty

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
