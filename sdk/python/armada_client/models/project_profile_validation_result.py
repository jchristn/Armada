from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="ProjectProfileValidationResult")

_WIRE_NAMES = camel_names(
    "IsValid",
    "Errors",
    "Warnings",
)


@_attrs_define
class ProjectProfileValidationResult:
    """
    Attributes:
        is_valid (bool):
        errors (list[str]):
        warnings (list[str]):
    """

    is_valid: bool
    errors: list[str]
    warnings: list[str]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        is_valid = self.is_valid

        errors = self.errors

        warnings = self.warnings

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "IsValid": is_valid,
                "Errors": errors,
                "Warnings": warnings,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        is_valid = d.pop("IsValid")

        errors = cast(list[str], d.pop("Errors"))

        warnings = cast(list[str], d.pop("Warnings"))

        project_profile_validation_result = cls(
            is_valid=is_valid,
            errors=errors,
            warnings=warnings,
        )

        project_profile_validation_result.additional_properties = d
        return project_profile_validation_result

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
