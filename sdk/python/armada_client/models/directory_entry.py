from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.directory_reach import DirectoryReach


T = TypeVar("T", bound="DirectoryEntry")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "Name",
    "Duties",
    "Skills",
    "Tags",
    "Shared",
    "HasOffice",
    "Full",
    "Handle",
    "Title",
    "Description",
    "ManagerEmployeeId",
    "ManagerName",
    "Reach",
)


@_attrs_define
class DirectoryEntry:
    """
    Attributes:
        employee_id (str):
        name (str):
        duties (list[DutyEnum]):
        skills (list[str]):
        tags (list[str]):
        shared (bool):
        has_office (bool):
        full (bool):
        handle (None | str | Unset):
        title (None | str | Unset):
        description (None | str | Unset):
        manager_employee_id (None | str | Unset):
        manager_name (None | str | Unset):
        reach (DirectoryReach | None | Unset):
    """

    employee_id: str
    name: str
    duties: list[DutyEnum]
    skills: list[str]
    tags: list[str]
    shared: bool
    has_office: bool
    full: bool
    handle: None | str | Unset = UNSET
    title: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    manager_employee_id: None | str | Unset = UNSET
    manager_name: None | str | Unset = UNSET
    reach: DirectoryReach | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.directory_reach import DirectoryReach  # noqa: PLC0415

        employee_id = self.employee_id

        name = self.name

        duties = []
        for duties_item_data in self.duties:
            duties_item = duties_item_data.value
            duties.append(duties_item)

        skills = self.skills

        tags = self.tags

        shared = self.shared

        has_office = self.has_office

        full = self.full

        handle: None | str | Unset
        if isinstance(self.handle, Unset):
            handle = UNSET
        else:
            handle = self.handle

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        manager_employee_id: None | str | Unset
        if isinstance(self.manager_employee_id, Unset):
            manager_employee_id = UNSET
        else:
            manager_employee_id = self.manager_employee_id

        manager_name: None | str | Unset
        if isinstance(self.manager_name, Unset):
            manager_name = UNSET
        else:
            manager_name = self.manager_name

        reach: dict[str, Any] | None | Unset
        if isinstance(self.reach, Unset):
            reach = UNSET
        elif isinstance(self.reach, DirectoryReach):
            reach = self.reach.to_dict()
        else:
            reach = self.reach

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "Name": name,
                "Duties": duties,
                "Skills": skills,
                "Tags": tags,
                "Shared": shared,
                "HasOffice": has_office,
                "Full": full,
            }
        )
        if handle is not UNSET:
            field_dict["Handle"] = handle
        if title is not UNSET:
            field_dict["Title"] = title
        if description is not UNSET:
            field_dict["Description"] = description
        if manager_employee_id is not UNSET:
            field_dict["ManagerEmployeeId"] = manager_employee_id
        if manager_name is not UNSET:
            field_dict["ManagerName"] = manager_name
        if reach is not UNSET:
            field_dict["Reach"] = reach

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.directory_reach import DirectoryReach  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        name = d.pop("Name")

        duties = []
        _duties = d.pop("Duties")
        for duties_item_data in _duties:
            duties_item = DutyEnum(duties_item_data)

            duties.append(duties_item)

        skills = cast(list[str], d.pop("Skills"))

        tags = cast(list[str], d.pop("Tags"))

        shared = d.pop("Shared")

        has_office = d.pop("HasOffice")

        full = d.pop("Full")

        def _parse_handle(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        handle = _parse_handle(d.pop("Handle", UNSET))

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_manager_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        manager_employee_id = _parse_manager_employee_id(d.pop("ManagerEmployeeId", UNSET))

        def _parse_manager_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        manager_name = _parse_manager_name(d.pop("ManagerName", UNSET))

        def _parse_reach(data: object) -> DirectoryReach | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                reach_type_0 = DirectoryReach.from_dict(data)

                return reach_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DirectoryReach | None | Unset, data)

        reach = _parse_reach(d.pop("Reach", UNSET))

        directory_entry = cls(
            employee_id=employee_id,
            name=name,
            duties=duties,
            skills=skills,
            tags=tags,
            shared=shared,
            has_office=has_office,
            full=full,
            handle=handle,
            title=title,
            description=description,
            manager_employee_id=manager_employee_id,
            manager_name=manager_name,
            reach=reach,
        )

        directory_entry.additional_properties = d
        return directory_entry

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
