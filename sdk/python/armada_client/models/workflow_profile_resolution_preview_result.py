from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.workflow_profile_resolution_mode_enum import WorkflowProfileResolutionModeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.workflow_profile import WorkflowProfile
    from ..models.workflow_profile_command_preview import WorkflowProfileCommandPreview


T = TypeVar("T", bound="WorkflowProfileResolutionPreviewResult")

_WIRE_NAMES = camel_names(
    "ResolutionMode",
    "AvailableCheckTypes",
    "CommandPreviews",
    "ResolvedProfile",
)


@_attrs_define
class WorkflowProfileResolutionPreviewResult:
    """
    Attributes:
        resolution_mode (WorkflowProfileResolutionModeEnum):
        available_check_types (list[str]):
        command_previews (list[WorkflowProfileCommandPreview]):
        resolved_profile (None | Unset | WorkflowProfile):
    """

    resolution_mode: WorkflowProfileResolutionModeEnum
    available_check_types: list[str]
    command_previews: list[WorkflowProfileCommandPreview]
    resolved_profile: None | Unset | WorkflowProfile = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.workflow_profile import WorkflowProfile  # noqa: PLC0415

        resolution_mode = self.resolution_mode.value

        available_check_types = self.available_check_types

        command_previews = []
        for command_previews_item_data in self.command_previews:
            command_previews_item = command_previews_item_data.to_dict()
            command_previews.append(command_previews_item)

        resolved_profile: dict[str, Any] | None | Unset
        if isinstance(self.resolved_profile, Unset):
            resolved_profile = UNSET
        elif isinstance(self.resolved_profile, WorkflowProfile):
            resolved_profile = self.resolved_profile.to_dict()
        else:
            resolved_profile = self.resolved_profile

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ResolutionMode": resolution_mode,
                "AvailableCheckTypes": available_check_types,
                "CommandPreviews": command_previews,
            }
        )
        if resolved_profile is not UNSET:
            field_dict["ResolvedProfile"] = resolved_profile

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.workflow_profile import WorkflowProfile  # noqa: PLC0415
        from ..models.workflow_profile_command_preview import WorkflowProfileCommandPreview  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        resolution_mode = WorkflowProfileResolutionModeEnum(d.pop("ResolutionMode"))

        available_check_types = cast(list[str], d.pop("AvailableCheckTypes"))

        command_previews = []
        _command_previews = d.pop("CommandPreviews")
        for command_previews_item_data in _command_previews:
            command_previews_item = WorkflowProfileCommandPreview.from_dict(command_previews_item_data)

            command_previews.append(command_previews_item)

        def _parse_resolved_profile(data: object) -> None | Unset | WorkflowProfile:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                resolved_profile_type_0 = WorkflowProfile.from_dict(data)

                return resolved_profile_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | WorkflowProfile, data)

        resolved_profile = _parse_resolved_profile(d.pop("ResolvedProfile", UNSET))

        workflow_profile_resolution_preview_result = cls(
            resolution_mode=resolution_mode,
            available_check_types=available_check_types,
            command_previews=command_previews,
            resolved_profile=resolved_profile,
        )

        workflow_profile_resolution_preview_result.additional_properties = d
        return workflow_profile_resolution_preview_result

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
