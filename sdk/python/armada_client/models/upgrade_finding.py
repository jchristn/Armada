from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.upgrade_finding_kind_enum import UpgradeFindingKindEnum
from ..models.upgrade_finding_severity_enum import UpgradeFindingSeverityEnum
from ..wire import camel_names

T = TypeVar("T", bound="UpgradeFinding")

_WIRE_NAMES = camel_names(
    "Kind",
    "Severity",
    "Subject",
    "Message",
    "Count",
)


@_attrs_define
class UpgradeFinding:
    """
    Attributes:
        kind (UpgradeFindingKindEnum):
        severity (UpgradeFindingSeverityEnum):
        subject (str):
        message (str):
        count (int):
    """

    kind: UpgradeFindingKindEnum
    severity: UpgradeFindingSeverityEnum
    subject: str
    message: str
    count: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind.value

        severity = self.severity.value

        subject = self.subject

        message = self.message

        count = self.count

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "Severity": severity,
                "Subject": subject,
                "Message": message,
                "Count": count,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = UpgradeFindingKindEnum(d.pop("Kind"))

        severity = UpgradeFindingSeverityEnum(d.pop("Severity"))

        subject = d.pop("Subject")

        message = d.pop("Message")

        count = d.pop("Count")

        upgrade_finding = cls(
            kind=kind,
            severity=severity,
            subject=subject,
            message=message,
            count=count,
        )

        upgrade_finding.additional_properties = d
        return upgrade_finding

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
