from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="EmployeeTemplateLibraryEntry")

_WIRE_NAMES = camel_names(
    "Name",
    "Title",
    "Duties",
    "PlannedDuties",
    "Order",
    "Added",
    "Category",
    "Description",
    "ReportsTo",
    "Markdown",
)


@_attrs_define
class EmployeeTemplateLibraryEntry:
    """
    Attributes:
        name (str):
        title (str):
        duties (list[DutyEnum]):
        planned_duties (list[str]):
        order (int):
        added (bool):
        category (None | str | Unset):
        description (None | str | Unset):
        reports_to (None | str | Unset):
        markdown (None | str | Unset):
    """

    name: str
    title: str
    duties: list[DutyEnum]
    planned_duties: list[str]
    order: int
    added: bool
    category: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    reports_to: None | str | Unset = UNSET
    markdown: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        title = self.title

        duties = []
        for duties_item_data in self.duties:
            duties_item = duties_item_data.value
            duties.append(duties_item)

        planned_duties = self.planned_duties

        order = self.order

        added = self.added

        category: None | str | Unset
        if isinstance(self.category, Unset):
            category = UNSET
        else:
            category = self.category

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        reports_to: None | str | Unset
        if isinstance(self.reports_to, Unset):
            reports_to = UNSET
        else:
            reports_to = self.reports_to

        markdown: None | str | Unset
        if isinstance(self.markdown, Unset):
            markdown = UNSET
        else:
            markdown = self.markdown

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "Title": title,
                "Duties": duties,
                "PlannedDuties": planned_duties,
                "Order": order,
                "Added": added,
            }
        )
        if category is not UNSET:
            field_dict["Category"] = category
        if description is not UNSET:
            field_dict["Description"] = description
        if reports_to is not UNSET:
            field_dict["ReportsTo"] = reports_to
        if markdown is not UNSET:
            field_dict["Markdown"] = markdown

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        title = d.pop("Title")

        duties = []
        _duties = d.pop("Duties")
        for duties_item_data in _duties:
            duties_item = DutyEnum(duties_item_data)

            duties.append(duties_item)

        planned_duties = cast(list[str], d.pop("PlannedDuties"))

        order = d.pop("Order")

        added = d.pop("Added")

        def _parse_category(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        category = _parse_category(d.pop("Category", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_reports_to(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reports_to = _parse_reports_to(d.pop("ReportsTo", UNSET))

        def _parse_markdown(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        markdown = _parse_markdown(d.pop("Markdown", UNSET))

        employee_template_library_entry = cls(
            name=name,
            title=title,
            duties=duties,
            planned_duties=planned_duties,
            order=order,
            added=added,
            category=category,
            description=description,
            reports_to=reports_to,
            markdown=markdown,
        )

        employee_template_library_entry.additional_properties = d
        return employee_template_library_entry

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
