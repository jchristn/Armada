from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.a2a_peer_state_enum import A2APeerStateEnum
from ..models.duty_enum import DutyEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="A2APeerRequest")

_WIRE_NAMES = camel_names(
    "Name",
    "Description",
    "Employees",
    "Duties",
    "TasksPerHour",
    "TasksAtOnce",
    "TasksPerDay",
    "State",
    "Reason",
)


@_attrs_define
class A2APeerRequest:
    """
    Attributes:
        name (None | str | Unset):
        description (None | str | Unset):
        employees (list[str] | None | Unset):
        duties (list[DutyEnum] | None | Unset):
        tasks_per_hour (int | None | Unset):
        tasks_at_once (int | None | Unset):
        tasks_per_day (int | None | Unset):
        state (A2APeerStateEnum | None | Unset):
        reason (None | str | Unset):
    """

    name: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    employees: list[str] | None | Unset = UNSET
    duties: list[DutyEnum] | None | Unset = UNSET
    tasks_per_hour: int | None | Unset = UNSET
    tasks_at_once: int | None | Unset = UNSET
    tasks_per_day: int | None | Unset = UNSET
    state: A2APeerStateEnum | None | Unset = UNSET
    reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        employees: list[str] | None | Unset
        if isinstance(self.employees, Unset):
            employees = UNSET
        elif isinstance(self.employees, list):
            employees = self.employees

        else:
            employees = self.employees

        duties: list[str] | None | Unset
        if isinstance(self.duties, Unset):
            duties = UNSET
        elif isinstance(self.duties, list):
            duties = []
            for duties_type_0_item_data in self.duties:
                duties_type_0_item = duties_type_0_item_data.value
                duties.append(duties_type_0_item)

        else:
            duties = self.duties

        tasks_per_hour: int | None | Unset
        if isinstance(self.tasks_per_hour, Unset):
            tasks_per_hour = UNSET
        else:
            tasks_per_hour = self.tasks_per_hour

        tasks_at_once: int | None | Unset
        if isinstance(self.tasks_at_once, Unset):
            tasks_at_once = UNSET
        else:
            tasks_at_once = self.tasks_at_once

        tasks_per_day: int | None | Unset
        if isinstance(self.tasks_per_day, Unset):
            tasks_per_day = UNSET
        else:
            tasks_per_day = self.tasks_per_day

        state: None | str | Unset
        if isinstance(self.state, Unset):
            state = UNSET
        elif isinstance(self.state, A2APeerStateEnum):
            state = self.state.value
        else:
            state = self.state

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if name is not UNSET:
            field_dict["Name"] = name
        if description is not UNSET:
            field_dict["Description"] = description
        if employees is not UNSET:
            field_dict["Employees"] = employees
        if duties is not UNSET:
            field_dict["Duties"] = duties
        if tasks_per_hour is not UNSET:
            field_dict["TasksPerHour"] = tasks_per_hour
        if tasks_at_once is not UNSET:
            field_dict["TasksAtOnce"] = tasks_at_once
        if tasks_per_day is not UNSET:
            field_dict["TasksPerDay"] = tasks_per_day
        if state is not UNSET:
            field_dict["State"] = state
        if reason is not UNSET:
            field_dict["Reason"] = reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_employees(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                employees_type_0 = cast(list[str], data)

                return employees_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        employees = _parse_employees(d.pop("Employees", UNSET))

        def _parse_duties(data: object) -> list[DutyEnum] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                duties_type_0 = []
                _duties_type_0 = data
                for duties_type_0_item_data in _duties_type_0:
                    duties_type_0_item = DutyEnum(duties_type_0_item_data)

                    duties_type_0.append(duties_type_0_item)

                return duties_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[DutyEnum] | None | Unset, data)

        duties = _parse_duties(d.pop("Duties", UNSET))

        def _parse_tasks_per_hour(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        tasks_per_hour = _parse_tasks_per_hour(d.pop("TasksPerHour", UNSET))

        def _parse_tasks_at_once(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        tasks_at_once = _parse_tasks_at_once(d.pop("TasksAtOnce", UNSET))

        def _parse_tasks_per_day(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        tasks_per_day = _parse_tasks_per_day(d.pop("TasksPerDay", UNSET))

        def _parse_state(data: object) -> A2APeerStateEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                state_type_0 = A2APeerStateEnum(data)

                return state_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(A2APeerStateEnum | None | Unset, data)

        state = _parse_state(d.pop("State", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        a2a_peer_request = cls(
            name=name,
            description=description,
            employees=employees,
            duties=duties,
            tasks_per_hour=tasks_per_hour,
            tasks_at_once=tasks_at_once,
            tasks_per_day=tasks_per_day,
            state=state,
            reason=reason,
        )

        a2a_peer_request.additional_properties = d
        return a2a_peer_request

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
