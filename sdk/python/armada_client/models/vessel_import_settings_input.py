from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="VesselImportSettingsInput")

_WIRE_NAMES = camel_names(
    "AllowedRoots",
    "MaxDepth",
    "ExcludedDirectoryNames",
    "InlineBatchLimit",
    "CategorizationTimeoutMinutes",
)


@_attrs_define
class VesselImportSettingsInput:
    """
    Attributes:
        allowed_roots (list[str] | Unset):
        max_depth (int | Unset):
        excluded_directory_names (list[str] | Unset):
        inline_batch_limit (int | Unset):
        categorization_timeout_minutes (int | Unset):
    """

    allowed_roots: list[str] | Unset = UNSET
    max_depth: int | Unset = UNSET
    excluded_directory_names: list[str] | Unset = UNSET
    inline_batch_limit: int | Unset = UNSET
    categorization_timeout_minutes: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        allowed_roots: list[str] | Unset = UNSET
        if not isinstance(self.allowed_roots, Unset):
            allowed_roots = self.allowed_roots

        max_depth = self.max_depth

        excluded_directory_names: list[str] | Unset = UNSET
        if not isinstance(self.excluded_directory_names, Unset):
            excluded_directory_names = self.excluded_directory_names

        inline_batch_limit = self.inline_batch_limit

        categorization_timeout_minutes = self.categorization_timeout_minutes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if allowed_roots is not UNSET:
            field_dict["AllowedRoots"] = allowed_roots
        if max_depth is not UNSET:
            field_dict["MaxDepth"] = max_depth
        if excluded_directory_names is not UNSET:
            field_dict["ExcludedDirectoryNames"] = excluded_directory_names
        if inline_batch_limit is not UNSET:
            field_dict["InlineBatchLimit"] = inline_batch_limit
        if categorization_timeout_minutes is not UNSET:
            field_dict["CategorizationTimeoutMinutes"] = categorization_timeout_minutes

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        allowed_roots = cast(list[str], d.pop("AllowedRoots", UNSET))

        max_depth = d.pop("MaxDepth", UNSET)

        excluded_directory_names = cast(list[str], d.pop("ExcludedDirectoryNames", UNSET))

        inline_batch_limit = d.pop("InlineBatchLimit", UNSET)

        categorization_timeout_minutes = d.pop("CategorizationTimeoutMinutes", UNSET)

        vessel_import_settings_input = cls(
            allowed_roots=allowed_roots,
            max_depth=max_depth,
            excluded_directory_names=excluded_directory_names,
            inline_batch_limit=inline_batch_limit,
            categorization_timeout_minutes=categorization_timeout_minutes,
        )

        vessel_import_settings_input.additional_properties = d
        return vessel_import_settings_input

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
