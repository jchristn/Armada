from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.outward_post_kind_enum import OutwardPostKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="OutwardPostRequest")

_WIRE_NAMES = camel_names(
    "Kind",
    "VesselId",
    "Target",
    "Text",
    "ReleaseId",
)


@_attrs_define
class OutwardPostRequest:
    """
    Attributes:
        kind (None | OutwardPostKindEnum | Unset):
        vessel_id (None | str | Unset):
        target (None | str | Unset):
        text (None | str | Unset):
        release_id (None | str | Unset):
    """

    kind: None | OutwardPostKindEnum | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    target: None | str | Unset = UNSET
    text: None | str | Unset = UNSET
    release_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind: None | str | Unset
        if isinstance(self.kind, Unset):
            kind = UNSET
        elif isinstance(self.kind, OutwardPostKindEnum):
            kind = self.kind.value
        else:
            kind = self.kind

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        target: None | str | Unset
        if isinstance(self.target, Unset):
            target = UNSET
        else:
            target = self.target

        text: None | str | Unset
        if isinstance(self.text, Unset):
            text = UNSET
        else:
            text = self.text

        release_id: None | str | Unset
        if isinstance(self.release_id, Unset):
            release_id = UNSET
        else:
            release_id = self.release_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if target is not UNSET:
            field_dict["Target"] = target
        if text is not UNSET:
            field_dict["Text"] = text
        if release_id is not UNSET:
            field_dict["ReleaseId"] = release_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_kind(data: object) -> None | OutwardPostKindEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                kind_type_0 = OutwardPostKindEnum(data)

                return kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | OutwardPostKindEnum | Unset, data)

        kind = _parse_kind(d.pop("Kind", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_target(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        target = _parse_target(d.pop("Target", UNSET))

        def _parse_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        text = _parse_text(d.pop("Text", UNSET))

        def _parse_release_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        release_id = _parse_release_id(d.pop("ReleaseId", UNSET))

        outward_post_request = cls(
            kind=kind,
            vessel_id=vessel_id,
            target=target,
            text=text,
            release_id=release_id,
        )

        outward_post_request.additional_properties = d
        return outward_post_request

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
