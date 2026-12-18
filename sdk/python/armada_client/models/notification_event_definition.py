from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.notification_event_severity_enum import NotificationEventSeverityEnum
from ..wire import camel_names

T = TypeVar("T", bound="NotificationEventDefinition")

_WIRE_NAMES = camel_names(
    "Name",
    "Severity",
    "Description",
)


@_attrs_define
class NotificationEventDefinition:
    """
    Attributes:
        name (str):
        severity (NotificationEventSeverityEnum):
        description (str):
    """

    name: str
    severity: NotificationEventSeverityEnum
    description: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        severity = self.severity.value

        description = self.description

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "Severity": severity,
                "Description": description,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        severity = NotificationEventSeverityEnum(d.pop("Severity"))

        description = d.pop("Description")

        notification_event_definition = cls(
            name=name,
            severity=severity,
            description=description,
        )

        notification_event_definition.additional_properties = d
        return notification_event_definition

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
