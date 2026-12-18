from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.manifest_checklist_item import ManifestChecklistItem
    from ..models.manifest_step import ManifestStep
    from ..models.manifest_validation_error import ManifestValidationError


T = TypeVar("T", bound="ManifestPlan")

_WIRE_NAMES = camel_names(
    "Valid",
    "Errors",
    "Steps",
    "Checklist",
    "WidensAuthority",
    "ApiVersion",
    "Name",
)


@_attrs_define
class ManifestPlan:
    """
    Attributes:
        valid (bool):
        errors (list[ManifestValidationError]):
        steps (list[ManifestStep]):
        checklist (list[ManifestChecklistItem]):
        widens_authority (bool):
        api_version (None | str | Unset):
        name (None | str | Unset):
    """

    valid: bool
    errors: list[ManifestValidationError]
    steps: list[ManifestStep]
    checklist: list[ManifestChecklistItem]
    widens_authority: bool
    api_version: None | str | Unset = UNSET
    name: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        valid = self.valid

        errors = []
        for errors_item_data in self.errors:
            errors_item = errors_item_data.to_dict()
            errors.append(errors_item)

        steps = []
        for steps_item_data in self.steps:
            steps_item = steps_item_data.to_dict()
            steps.append(steps_item)

        checklist = []
        for checklist_item_data in self.checklist:
            checklist_item = checklist_item_data.to_dict()
            checklist.append(checklist_item)

        widens_authority = self.widens_authority

        api_version: None | str | Unset
        if isinstance(self.api_version, Unset):
            api_version = UNSET
        else:
            api_version = self.api_version

        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Valid": valid,
                "Errors": errors,
                "Steps": steps,
                "Checklist": checklist,
                "WidensAuthority": widens_authority,
            }
        )
        if api_version is not UNSET:
            field_dict["ApiVersion"] = api_version
        if name is not UNSET:
            field_dict["Name"] = name

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.manifest_checklist_item import ManifestChecklistItem  # noqa: PLC0415
        from ..models.manifest_step import ManifestStep  # noqa: PLC0415
        from ..models.manifest_validation_error import ManifestValidationError  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        valid = d.pop("Valid")

        errors = []
        _errors = d.pop("Errors")
        for errors_item_data in _errors:
            errors_item = ManifestValidationError.from_dict(errors_item_data)

            errors.append(errors_item)

        steps = []
        _steps = d.pop("Steps")
        for steps_item_data in _steps:
            steps_item = ManifestStep.from_dict(steps_item_data)

            steps.append(steps_item)

        checklist = []
        _checklist = d.pop("Checklist")
        for checklist_item_data in _checklist:
            checklist_item = ManifestChecklistItem.from_dict(checklist_item_data)

            checklist.append(checklist_item)

        widens_authority = d.pop("WidensAuthority")

        def _parse_api_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        api_version = _parse_api_version(d.pop("ApiVersion", UNSET))

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

        manifest_plan = cls(
            valid=valid,
            errors=errors,
            steps=steps,
            checklist=checklist,
            widens_authority=widens_authority,
            api_version=api_version,
            name=name,
        )

        manifest_plan.additional_properties = d
        return manifest_plan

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
