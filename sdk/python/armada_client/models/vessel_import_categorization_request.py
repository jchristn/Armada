from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="VesselImportCategorizationRequest")

_WIRE_NAMES = camel_names(
    "Enabled",
    "CaptainId",
    "Prompt",
    "ApplyAutomatically",
)


@_attrs_define
class VesselImportCategorizationRequest:
    """
    Attributes:
        enabled (bool | Unset):
        captain_id (None | str | Unset):
        prompt (None | str | Unset):
        apply_automatically (bool | Unset):
    """

    enabled: bool | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    prompt: None | str | Unset = UNSET
    apply_automatically: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        enabled = self.enabled

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        prompt: None | str | Unset
        if isinstance(self.prompt, Unset):
            prompt = UNSET
        else:
            prompt = self.prompt

        apply_automatically = self.apply_automatically

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if enabled is not UNSET:
            field_dict["Enabled"] = enabled
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if prompt is not UNSET:
            field_dict["Prompt"] = prompt
        if apply_automatically is not UNSET:
            field_dict["ApplyAutomatically"] = apply_automatically

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        enabled = d.pop("Enabled", UNSET)

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_prompt(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        prompt = _parse_prompt(d.pop("Prompt", UNSET))

        apply_automatically = d.pop("ApplyAutomatically", UNSET)

        vessel_import_categorization_request = cls(
            enabled=enabled,
            captain_id=captain_id,
            prompt=prompt,
            apply_automatically=apply_automatically,
        )

        vessel_import_categorization_request.additional_properties = d
        return vessel_import_categorization_request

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
