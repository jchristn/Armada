from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxScope")

_WIRE_NAMES = camel_names(
    "ScopedFiles",
    "OutOfScopeFiles",
    "OutOfScopeFileTotal",
    "BoundaryFindings",
)


@_attrs_define
class BlackBoxScope:
    """
    Attributes:
        scoped_files (list[str]):
        out_of_scope_files (list[str]):
        out_of_scope_file_total (int):
        boundary_findings (list[str]):
    """

    scoped_files: list[str]
    out_of_scope_files: list[str]
    out_of_scope_file_total: int
    boundary_findings: list[str]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        scoped_files = self.scoped_files

        out_of_scope_files = self.out_of_scope_files

        out_of_scope_file_total = self.out_of_scope_file_total

        boundary_findings = self.boundary_findings

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ScopedFiles": scoped_files,
                "OutOfScopeFiles": out_of_scope_files,
                "OutOfScopeFileTotal": out_of_scope_file_total,
                "BoundaryFindings": boundary_findings,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        scoped_files = cast(list[str], d.pop("ScopedFiles"))

        out_of_scope_files = cast(list[str], d.pop("OutOfScopeFiles"))

        out_of_scope_file_total = d.pop("OutOfScopeFileTotal")

        boundary_findings = cast(list[str], d.pop("BoundaryFindings"))

        black_box_scope = cls(
            scoped_files=scoped_files,
            out_of_scope_files=out_of_scope_files,
            out_of_scope_file_total=out_of_scope_file_total,
            boundary_findings=boundary_findings,
        )

        black_box_scope.additional_properties = d
        return black_box_scope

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
