from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.readiness_severity_enum import ReadinessSeverityEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="VesselSetupChecklistItem")

_WIRE_NAMES = camel_names(
    "Code",
    "Severity",
    "Title",
    "Message",
    "IsSatisfied",
    "ActionLabel",
    "ActionRoute",
)


@_attrs_define
class VesselSetupChecklistItem:
    """
    Attributes:
        code (str):
        severity (ReadinessSeverityEnum):
        title (str):
        message (str):
        is_satisfied (bool):
        action_label (None | str | Unset):
        action_route (None | str | Unset):
    """

    code: str
    severity: ReadinessSeverityEnum
    title: str
    message: str
    is_satisfied: bool
    action_label: None | str | Unset = UNSET
    action_route: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        code = self.code

        severity = self.severity.value

        title = self.title

        message = self.message

        is_satisfied = self.is_satisfied

        action_label: None | str | Unset
        if isinstance(self.action_label, Unset):
            action_label = UNSET
        else:
            action_label = self.action_label

        action_route: None | str | Unset
        if isinstance(self.action_route, Unset):
            action_route = UNSET
        else:
            action_route = self.action_route

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Code": code,
                "Severity": severity,
                "Title": title,
                "Message": message,
                "IsSatisfied": is_satisfied,
            }
        )
        if action_label is not UNSET:
            field_dict["ActionLabel"] = action_label
        if action_route is not UNSET:
            field_dict["ActionRoute"] = action_route

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        code = d.pop("Code")

        severity = ReadinessSeverityEnum(d.pop("Severity"))

        title = d.pop("Title")

        message = d.pop("Message")

        is_satisfied = d.pop("IsSatisfied")

        def _parse_action_label(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        action_label = _parse_action_label(d.pop("ActionLabel", UNSET))

        def _parse_action_route(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        action_route = _parse_action_route(d.pop("ActionRoute", UNSET))

        vessel_setup_checklist_item = cls(
            code=code,
            severity=severity,
            title=title,
            message=message,
            is_satisfied=is_satisfied,
            action_label=action_label,
            action_route=action_route,
        )

        vessel_setup_checklist_item.additional_properties = d
        return vessel_setup_checklist_item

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
