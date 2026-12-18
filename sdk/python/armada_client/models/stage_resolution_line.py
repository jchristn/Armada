from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.stage_employee_source_enum import StageEmployeeSourceEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="StageResolutionLine")

_WIRE_NAMES = camel_names(
    "Order",
    "Source",
    "Explanation",
    "Duty",
    "EmployeeId",
    "EmployeeName",
)


@_attrs_define
class StageResolutionLine:
    """
    Attributes:
        order (int):
        source (StageEmployeeSourceEnum):
        explanation (str):
        duty (DutyEnum | None | Unset):
        employee_id (None | str | Unset):
        employee_name (None | str | Unset):
    """

    order: int
    source: StageEmployeeSourceEnum
    explanation: str
    duty: DutyEnum | None | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        order = self.order

        source = self.source.value

        explanation = self.explanation

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Order": order,
                "Source": source,
                "Explanation": explanation,
            }
        )
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        order = d.pop("Order")

        source = StageEmployeeSourceEnum(d.pop("Source"))

        explanation = d.pop("Explanation")

        def _parse_duty(data: object) -> DutyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                duty_type_0 = DutyEnum(data)

                return duty_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DutyEnum | None | Unset, data)

        duty = _parse_duty(d.pop("Duty", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        stage_resolution_line = cls(
            order=order,
            source=source,
            explanation=explanation,
            duty=duty,
            employee_id=employee_id,
            employee_name=employee_name,
        )

        stage_resolution_line.additional_properties = d
        return stage_resolution_line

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
