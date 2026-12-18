from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ManifestApplyRequest")

_WIRE_NAMES = camel_names(
    "Manifest",
    "Reason",
    "GrantAuthority",
    "Only",
)


@_attrs_define
class ManifestApplyRequest:
    """
    Attributes:
        manifest (None | str | Unset):
        reason (None | str | Unset):
        grant_authority (bool | Unset):
        only (list[str] | Unset):
    """

    manifest: None | str | Unset = UNSET
    reason: None | str | Unset = UNSET
    grant_authority: bool | Unset = UNSET
    only: list[str] | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        manifest: None | str | Unset
        if isinstance(self.manifest, Unset):
            manifest = UNSET
        else:
            manifest = self.manifest

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        grant_authority = self.grant_authority

        only: list[str] | Unset = UNSET
        if not isinstance(self.only, Unset):
            only = self.only

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if manifest is not UNSET:
            field_dict["Manifest"] = manifest
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if grant_authority is not UNSET:
            field_dict["GrantAuthority"] = grant_authority
        if only is not UNSET:
            field_dict["Only"] = only

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_manifest(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        manifest = _parse_manifest(d.pop("Manifest", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        grant_authority = d.pop("GrantAuthority", UNSET)

        only = cast(list[str], d.pop("Only", UNSET))

        manifest_apply_request = cls(
            manifest=manifest,
            reason=reason,
            grant_authority=grant_authority,
            only=only,
        )

        manifest_apply_request.additional_properties = d
        return manifest_apply_request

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
