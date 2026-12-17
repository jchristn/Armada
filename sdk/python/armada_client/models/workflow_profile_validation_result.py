from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.workflow_profile_command_preview import WorkflowProfileCommandPreview


T = TypeVar("T", bound="WorkflowProfileValidationResult")

_WIRE_NAMES = camel_names(
    "IsValid",
    "Errors",
    "Warnings",
    "AvailableCheckTypes",
    "CommandPreviews",
)


@_attrs_define
class WorkflowProfileValidationResult:
    """
    Attributes:
        is_valid (bool):
        errors (list[str]):
        warnings (list[str]):
        available_check_types (list[str]):
        command_previews (list[WorkflowProfileCommandPreview]):
    """

    is_valid: bool
    errors: list[str]
    warnings: list[str]
    available_check_types: list[str]
    command_previews: list[WorkflowProfileCommandPreview]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        is_valid = self.is_valid

        errors = self.errors

        warnings = self.warnings

        available_check_types = self.available_check_types

        command_previews = []
        for command_previews_item_data in self.command_previews:
            command_previews_item = command_previews_item_data.to_dict()
            command_previews.append(command_previews_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "IsValid": is_valid,
                "Errors": errors,
                "Warnings": warnings,
                "AvailableCheckTypes": available_check_types,
                "CommandPreviews": command_previews,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.workflow_profile_command_preview import WorkflowProfileCommandPreview  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        is_valid = d.pop("IsValid")

        errors = cast(list[str], d.pop("Errors"))

        warnings = cast(list[str], d.pop("Warnings"))

        available_check_types = cast(list[str], d.pop("AvailableCheckTypes"))

        command_previews = []
        _command_previews = d.pop("CommandPreviews")
        for command_previews_item_data in _command_previews:
            command_previews_item = WorkflowProfileCommandPreview.from_dict(command_previews_item_data)

            command_previews.append(command_previews_item)

        workflow_profile_validation_result = cls(
            is_valid=is_valid,
            errors=errors,
            warnings=warnings,
            available_check_types=available_check_types,
            command_previews=command_previews,
        )

        workflow_profile_validation_result.additional_properties = d
        return workflow_profile_validation_result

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
