from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.repository_visibility_enum import RepositoryVisibilityEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="VesselScaffoldRequestInput")

_WIRE_NAMES = camel_names(
    "Name",
    "Account",
    "Visibility",
    "FleetId",
    "Template",
    "Description",
    "Instructions",
    "DefaultBranch",
)


@_attrs_define
class VesselScaffoldRequestInput:
    """
    Attributes:
        name (str | Unset):
        account (str | Unset):
        visibility (RepositoryVisibilityEnum | Unset):
        fleet_id (str | Unset):
        template (None | str | Unset):
        description (None | str | Unset):
        instructions (None | str | Unset):
        default_branch (None | str | Unset):
    """

    name: str | Unset = UNSET
    account: str | Unset = UNSET
    visibility: RepositoryVisibilityEnum | Unset = UNSET
    fleet_id: str | Unset = UNSET
    template: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    instructions: None | str | Unset = UNSET
    default_branch: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        account = self.account

        visibility: str | Unset = UNSET
        if not isinstance(self.visibility, Unset):
            visibility = self.visibility.value

        fleet_id = self.fleet_id

        template: None | str | Unset
        if isinstance(self.template, Unset):
            template = UNSET
        else:
            template = self.template

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        instructions: None | str | Unset
        if isinstance(self.instructions, Unset):
            instructions = UNSET
        else:
            instructions = self.instructions

        default_branch: None | str | Unset
        if isinstance(self.default_branch, Unset):
            default_branch = UNSET
        else:
            default_branch = self.default_branch

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if name is not UNSET:
            field_dict["Name"] = name
        if account is not UNSET:
            field_dict["Account"] = account
        if visibility is not UNSET:
            field_dict["Visibility"] = visibility
        if fleet_id is not UNSET:
            field_dict["FleetId"] = fleet_id
        if template is not UNSET:
            field_dict["Template"] = template
        if description is not UNSET:
            field_dict["Description"] = description
        if instructions is not UNSET:
            field_dict["Instructions"] = instructions
        if default_branch is not UNSET:
            field_dict["DefaultBranch"] = default_branch

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name", UNSET)

        account = d.pop("Account", UNSET)

        _visibility = d.pop("Visibility", UNSET)
        visibility: RepositoryVisibilityEnum | Unset
        if isinstance(_visibility, Unset):
            visibility = UNSET
        else:
            visibility = RepositoryVisibilityEnum(_visibility)

        fleet_id = d.pop("FleetId", UNSET)

        def _parse_template(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        template = _parse_template(d.pop("Template", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_instructions(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        instructions = _parse_instructions(d.pop("Instructions", UNSET))

        def _parse_default_branch(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        default_branch = _parse_default_branch(d.pop("DefaultBranch", UNSET))

        vessel_scaffold_request_input = cls(
            name=name,
            account=account,
            visibility=visibility,
            fleet_id=fleet_id,
            template=template,
            description=description,
            instructions=instructions,
            default_branch=default_branch,
        )

        vessel_scaffold_request_input.additional_properties = d
        return vessel_scaffold_request_input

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
