from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.organization_advice_kind_enum import OrganizationAdviceKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="OrganizationAdvice")

_WIRE_NAMES = camel_names(
    "Kind",
    "EmployeeId",
    "EmployeeName",
    "Message",
    "Suggestion",
    "RelatedEmployeeId",
    "RelatedEmployeeName",
)


@_attrs_define
class OrganizationAdvice:
    """
    Attributes:
        kind (OrganizationAdviceKindEnum):
        employee_id (str):
        employee_name (str):
        message (str):
        suggestion (str):
        related_employee_id (None | str | Unset):
        related_employee_name (None | str | Unset):
    """

    kind: OrganizationAdviceKindEnum
    employee_id: str
    employee_name: str
    message: str
    suggestion: str
    related_employee_id: None | str | Unset = UNSET
    related_employee_name: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind.value

        employee_id = self.employee_id

        employee_name = self.employee_name

        message = self.message

        suggestion = self.suggestion

        related_employee_id: None | str | Unset
        if isinstance(self.related_employee_id, Unset):
            related_employee_id = UNSET
        else:
            related_employee_id = self.related_employee_id

        related_employee_name: None | str | Unset
        if isinstance(self.related_employee_name, Unset):
            related_employee_name = UNSET
        else:
            related_employee_name = self.related_employee_name

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "EmployeeId": employee_id,
                "EmployeeName": employee_name,
                "Message": message,
                "Suggestion": suggestion,
            }
        )
        if related_employee_id is not UNSET:
            field_dict["RelatedEmployeeId"] = related_employee_id
        if related_employee_name is not UNSET:
            field_dict["RelatedEmployeeName"] = related_employee_name

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = OrganizationAdviceKindEnum(d.pop("Kind"))

        employee_id = d.pop("EmployeeId")

        employee_name = d.pop("EmployeeName")

        message = d.pop("Message")

        suggestion = d.pop("Suggestion")

        def _parse_related_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        related_employee_id = _parse_related_employee_id(d.pop("RelatedEmployeeId", UNSET))

        def _parse_related_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        related_employee_name = _parse_related_employee_name(d.pop("RelatedEmployeeName", UNSET))

        organization_advice = cls(
            kind=kind,
            employee_id=employee_id,
            employee_name=employee_name,
            message=message,
            suggestion=suggestion,
            related_employee_id=related_employee_id,
            related_employee_name=related_employee_name,
        )

        organization_advice.additional_properties = d
        return organization_advice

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
