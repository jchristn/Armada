from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_tool_source_kind_enum import CaptainToolSourceKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="CaptainToolSummary")

_WIRE_NAMES = camel_names(
    "Name",
    "Description",
    "RegistrationSource",
    "SourceKind",
    "InputSchemaJson",
)


@_attrs_define
class CaptainToolSummary:
    """
    Attributes:
        name (str):
        description (str):
        registration_source (str):
        source_kind (CaptainToolSourceKindEnum):
        input_schema_json (None | str | Unset):
    """

    name: str
    description: str
    registration_source: str
    source_kind: CaptainToolSourceKindEnum
    input_schema_json: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        description = self.description

        registration_source = self.registration_source

        source_kind = self.source_kind.value

        input_schema_json: None | str | Unset
        if isinstance(self.input_schema_json, Unset):
            input_schema_json = UNSET
        else:
            input_schema_json = self.input_schema_json

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "Description": description,
                "RegistrationSource": registration_source,
                "SourceKind": source_kind,
            }
        )
        if input_schema_json is not UNSET:
            field_dict["InputSchemaJson"] = input_schema_json

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        description = d.pop("Description")

        registration_source = d.pop("RegistrationSource")

        source_kind = CaptainToolSourceKindEnum(d.pop("SourceKind"))

        def _parse_input_schema_json(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        input_schema_json = _parse_input_schema_json(d.pop("InputSchemaJson", UNSET))

        captain_tool_summary = cls(
            name=name,
            description=description,
            registration_source=registration_source,
            source_kind=source_kind,
            input_schema_json=input_schema_json,
        )

        captain_tool_summary.additional_properties = d
        return captain_tool_summary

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
