from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.battery_grader_type_enum import BatteryGraderTypeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BatteryTaskInfo")

_WIRE_NAMES = camel_names(
    "Id",
    "Toolchain",
    "Title",
    "EmployeeName",
    "Grader",
)


@_attrs_define
class BatteryTaskInfo:
    """
    Attributes:
        id (str):
        toolchain (list[str]):
        title (None | str | Unset):
        employee_name (None | str | Unset):
        grader (BatteryGraderTypeEnum | None | Unset):
    """

    id: str
    toolchain: list[str]
    title: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    grader: BatteryGraderTypeEnum | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        toolchain = self.toolchain

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        grader: None | str | Unset
        if isinstance(self.grader, Unset):
            grader = UNSET
        elif isinstance(self.grader, BatteryGraderTypeEnum):
            grader = self.grader.value
        else:
            grader = self.grader

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Toolchain": toolchain,
            }
        )
        if title is not UNSET:
            field_dict["Title"] = title
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if grader is not UNSET:
            field_dict["Grader"] = grader

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        toolchain = cast(list[str], d.pop("Toolchain"))

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_grader(data: object) -> BatteryGraderTypeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                grader_type_0 = BatteryGraderTypeEnum(data)

                return grader_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BatteryGraderTypeEnum | None | Unset, data)

        grader = _parse_grader(d.pop("Grader", UNSET))

        battery_task_info = cls(
            id=id,
            toolchain=toolchain,
            title=title,
            employee_name=employee_name,
            grader=grader,
        )

        battery_task_info.additional_properties = d
        return battery_task_info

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
