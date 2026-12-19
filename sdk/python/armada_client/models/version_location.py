from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="VersionLocation")

_WIRE_NAMES = camel_names(
    "VesselId",
    "Ordinal",
    "Path",
    "Pattern",
    "Description",
)


@_attrs_define
class VersionLocation:
    """
    Attributes:
        vessel_id (str):
        ordinal (int):
        path (str):
        pattern (str):
        description (None | str | Unset):
    """

    vessel_id: str
    ordinal: int
    path: str
    pattern: str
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
        field_dict.update(
            {
                "VesselId": vessel_id,
                "Ordinal": ordinal,
                "Path": path,
                "Pattern": pattern,
            }
        )
        if description is not UNSET:
            field_dict["Description"] = description

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        ordinal = d.pop("Ordinal")

        path = d.pop("Path")

        pattern = d.pop("Pattern")

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        version_location = cls(
            vessel_id=vessel_id,
            ordinal=ordinal,
            path=path,
            pattern=pattern,
            description=description,
        )

        version_location.additional_properties = d
        return version_location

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
