from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.workflow_input_reference_provider_enum import WorkflowInputReferenceProviderEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="WorkflowInputReferenceInput")

_WIRE_NAMES = camel_names(
    "Provider",
    "Key",
    "EnvironmentName",
    "Description",
)


@_attrs_define
class WorkflowInputReferenceInput:
    """
    Attributes:
        provider (WorkflowInputReferenceProviderEnum | Unset):
        key (str | Unset):
        environment_name (None | str | Unset):
        description (None | str | Unset):
    """

    provider: WorkflowInputReferenceProviderEnum | Unset = UNSET
    key: str | Unset = UNSET
    environment_name: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        provider: str | Unset = UNSET
        if not isinstance(self.provider, Unset):
            provider = self.provider.value

        key = self.key

        environment_name: None | str | Unset
        if isinstance(self.environment_name, Unset):
            environment_name = UNSET
        else:
            environment_name = self.environment_name

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if provider is not UNSET:
            field_dict["Provider"] = provider
        if key is not UNSET:
            field_dict["Key"] = key
        if environment_name is not UNSET:
            field_dict["EnvironmentName"] = environment_name
        if description is not UNSET:
            field_dict["Description"] = description

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _provider = d.pop("Provider", UNSET)
        provider: WorkflowInputReferenceProviderEnum | Unset
        if isinstance(_provider, Unset):
            provider = UNSET
        else:
            provider = WorkflowInputReferenceProviderEnum(_provider)

        key = d.pop("Key", UNSET)

        def _parse_environment_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        environment_name = _parse_environment_name(d.pop("EnvironmentName", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        workflow_input_reference_input = cls(
            provider=provider,
            key=key,
            environment_name=environment_name,
            description=description,
        )

        workflow_input_reference_input.additional_properties = d
        return workflow_input_reference_input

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
