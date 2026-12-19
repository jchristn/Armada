from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.artifact_attachment_kind_enum import ArtifactAttachmentKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ArtifactAttachRequest")

_WIRE_NAMES = camel_names(
    "Kind",
    "TargetId",
)


@_attrs_define
class ArtifactAttachRequest:
    """
    Attributes:
        kind (ArtifactAttachmentKindEnum | None | Unset):
        target_id (None | str | Unset):
    """

    kind: ArtifactAttachmentKindEnum | None | Unset = UNSET
    target_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind: None | str | Unset
        if isinstance(self.kind, Unset):
            kind = UNSET
        elif isinstance(self.kind, ArtifactAttachmentKindEnum):
            kind = self.kind.value
        else:
            kind = self.kind

        target_id: None | str | Unset
        if isinstance(self.target_id, Unset):
            target_id = UNSET
        else:
            target_id = self.target_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if target_id is not UNSET:
            field_dict["TargetId"] = target_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_kind(data: object) -> ArtifactAttachmentKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                kind_type_0 = ArtifactAttachmentKindEnum(data)

                return kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ArtifactAttachmentKindEnum | None | Unset, data)

        kind = _parse_kind(d.pop("Kind", UNSET))

        def _parse_target_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        target_id = _parse_target_id(d.pop("TargetId", UNSET))

        artifact_attach_request = cls(
            kind=kind,
            target_id=target_id,
        )

        artifact_attach_request.additional_properties = d
        return artifact_attach_request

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
