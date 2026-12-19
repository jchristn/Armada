from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.insight_scope_kind_enum import InsightScopeKindEnum
from ..wire import camel_names

T = TypeVar("T", bound="InsightScope")

_WIRE_NAMES = camel_names(
    "Kind",
    "EmployeeIds",
    "IncludesDirect",
)


@_attrs_define
class InsightScope:
    """
    Attributes:
        kind (InsightScopeKindEnum):
        employee_ids (list[str]):
        includes_direct (bool):
    """

    kind: InsightScopeKindEnum
    employee_ids: list[str]
    includes_direct: bool
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind.value

        employee_ids = self.employee_ids

        includes_direct = self.includes_direct

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "EmployeeIds": employee_ids,
                "IncludesDirect": includes_direct,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = InsightScopeKindEnum(d.pop("Kind"))

        employee_ids = cast(list[str], d.pop("EmployeeIds"))

        includes_direct = d.pop("IncludesDirect")

        insight_scope = cls(
            kind=kind,
            employee_ids=employee_ids,
            includes_direct=includes_direct,
        )

        insight_scope.additional_properties = d
        return insight_scope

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
