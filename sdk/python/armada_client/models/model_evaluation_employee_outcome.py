from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.model_evaluation_count import ModelEvaluationCount


T = TypeVar("T", bound="ModelEvaluationEmployeeOutcome")

_WIRE_NAMES = camel_names(
    "EmployeeName",
    "Totals",
    "Tasks",
)


@_attrs_define
class ModelEvaluationEmployeeOutcome:
    """
    Attributes:
        employee_name (str):
        totals (ModelEvaluationCount):
        tasks (list[ModelEvaluationCount]):
    """

    employee_name: str
    totals: ModelEvaluationCount
    tasks: list[ModelEvaluationCount]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_name = self.employee_name

        totals = self.totals.to_dict()

        tasks = []
        for tasks_item_data in self.tasks:
            tasks_item = tasks_item_data.to_dict()
            tasks.append(tasks_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeName": employee_name,
                "Totals": totals,
                "Tasks": tasks,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.model_evaluation_count import ModelEvaluationCount  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_name = d.pop("EmployeeName")

        totals = ModelEvaluationCount.from_dict(d.pop("Totals"))

        tasks = []
        _tasks = d.pop("Tasks")
        for tasks_item_data in _tasks:
            tasks_item = ModelEvaluationCount.from_dict(tasks_item_data)

            tasks.append(tasks_item)

        model_evaluation_employee_outcome = cls(
            employee_name=employee_name,
            totals=totals,
            tasks=tasks,
        )

        model_evaluation_employee_outcome.additional_properties = d
        return model_evaluation_employee_outcome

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
