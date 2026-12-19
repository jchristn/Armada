from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="VersionLocationInput")

_WIRE_NAMES = camel_names(
    "VesselId",
    "Ordinal",
    "Path",
    "Pattern",
    "Description",
)


@_attrs_define
class VersionLocationInput:
    """
    Attributes:
        vessel_id (str | Unset):
        ordinal (int | Unset):
        path (str | Unset):
        pattern (str | Unset):
        description (None | str | Unset):
    """

    vessel_id: str | Unset = UNSET
    ordinal: int | Unset = UNSET
    path: str | Unset = UNSET
    pattern: str | Unset = UNSET
    description: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        ordinal = self.ordinal

        path = self.path

        pattern = self.pattern

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if ordinal is not UNSET:
            field_dict["Ordinal"] = ordinal
        if path is not UNSET:
            field_dict["Path"] = path
        if pattern is not UNSET:
            field_dict["Pattern"] = pattern
        if description is not UNSET:
            field_dict["Description"] = description

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId", UNSET)

        ordinal = d.pop("Ordinal", UNSET)

        path = d.pop("Path", UNSET)

        pattern = d.pop("Pattern", UNSET)

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        version_location_input = cls(
            vessel_id=vessel_id,
            ordinal=ordinal,
            path=path,
            pattern=pattern,
            description=description,
        )

        version_location_input.additional_properties = d
        return version_location_input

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
