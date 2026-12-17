from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="VesselToolchainProbe")

_WIRE_NAMES = camel_names(
    "Name",
    "Expected",
    "Available",
    "Version",
    "Evidence",
)


@_attrs_define
class VesselToolchainProbe:
    """
    Attributes:
        name (str):
        expected (bool):
        available (bool):
        version (None | str | Unset):
        evidence (None | str | Unset):
    """

    name: str
    expected: bool
    available: bool
    version: None | str | Unset = UNSET
    evidence: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        expected = self.expected

        available = self.available

        version: None | str | Unset
        if isinstance(self.version, Unset):
            version = UNSET
        else:
            version = self.version

        evidence: None | str | Unset
        if isinstance(self.evidence, Unset):
            evidence = UNSET
        else:
            evidence = self.evidence

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "Expected": expected,
                "Available": available,
            }
        )
        if version is not UNSET:
            field_dict["Version"] = version
        if evidence is not UNSET:
            field_dict["Evidence"] = evidence

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        expected = d.pop("Expected")

        available = d.pop("Available")

        def _parse_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        version = _parse_version(d.pop("Version", UNSET))

        def _parse_evidence(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        evidence = _parse_evidence(d.pop("Evidence", UNSET))

        vessel_toolchain_probe = cls(
            name=name,
            expected=expected,
            available=available,
            version=version,
            evidence=evidence,
        )

        vessel_toolchain_probe.additional_properties = d
        return vessel_toolchain_probe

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
