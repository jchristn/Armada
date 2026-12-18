from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.freezable_work_kind_enum import FreezableWorkKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="FreezableWorkItem")

_WIRE_NAMES = camel_names(
    "Kind",
    "Id",
    "Title",
    "Status",
    "Running",
    "EmployeeId",
    "LineageId",
)


@_attrs_define
class FreezableWorkItem:
    """
    Attributes:
        kind (FreezableWorkKindEnum):
        id (str):
        title (str):
        status (str):
        running (bool):
        employee_id (None | str | Unset):
        lineage_id (None | str | Unset):
    """

    kind: FreezableWorkKindEnum
    id: str
    title: str
    status: str
    running: bool
    employee_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind.value

        id = self.id

        title = self.title

        status = self.status

        running = self.running

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "Id": id,
                "Title": title,
                "Status": status,
                "Running": running,
            }
        )
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = FreezableWorkKindEnum(d.pop("Kind"))

        id = d.pop("Id")

        title = d.pop("Title")

        status = d.pop("Status")

        running = d.pop("Running")

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        freezable_work_item = cls(
            kind=kind,
            id=id,
            title=title,
            status=status,
            running=running,
            employee_id=employee_id,
            lineage_id=lineage_id,
        )

        freezable_work_item.additional_properties = d
        return freezable_work_item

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
