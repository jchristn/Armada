from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.artifact_attachment_kind_enum import ArtifactAttachmentKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ArtifactPutRequest")

_WIRE_NAMES = camel_names(
    "Name",
    "MediaType",
    "Text",
    "ContentBase64",
    "MissionId",
    "AttachTo",
    "AttachToId",
    "RetentionDays",
)


@_attrs_define
class ArtifactPutRequest:
    """
    Attributes:
        name (None | str | Unset):
        media_type (None | str | Unset):
        text (None | str | Unset):
        content_base_64 (None | str | Unset):
        mission_id (None | str | Unset):
        attach_to (ArtifactAttachmentKindEnum | None | Unset):
        attach_to_id (None | str | Unset):
        retention_days (int | None | Unset):
    """

    name: None | str | Unset = UNSET
    media_type: None | str | Unset = UNSET
    text: None | str | Unset = UNSET
    content_base_64: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    attach_to: ArtifactAttachmentKindEnum | None | Unset = UNSET
    attach_to_id: None | str | Unset = UNSET
    retention_days: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        media_type: None | str | Unset
        if isinstance(self.media_type, Unset):
            media_type = UNSET
        else:
            media_type = self.media_type

        text: None | str | Unset
        if isinstance(self.text, Unset):
            text = UNSET
        else:
            text = self.text

        content_base_64: None | str | Unset
        if isinstance(self.content_base_64, Unset):
            content_base_64 = UNSET
        else:
            content_base_64 = self.content_base_64

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        attach_to: None | str | Unset
        if isinstance(self.attach_to, Unset):
            attach_to = UNSET
        elif isinstance(self.attach_to, ArtifactAttachmentKindEnum):
            attach_to = self.attach_to.value
        else:
            attach_to = self.attach_to

        attach_to_id: None | str | Unset
        if isinstance(self.attach_to_id, Unset):
            attach_to_id = UNSET
        else:
            attach_to_id = self.attach_to_id

        retention_days: int | None | Unset
        if isinstance(self.retention_days, Unset):
            retention_days = UNSET
        else:
            retention_days = self.retention_days

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if name is not UNSET:
            field_dict["Name"] = name
        if media_type is not UNSET:
            field_dict["MediaType"] = media_type
        if text is not UNSET:
            field_dict["Text"] = text
        if content_base_64 is not UNSET:
            field_dict["ContentBase64"] = content_base_64
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if attach_to is not UNSET:
            field_dict["AttachTo"] = attach_to
        if attach_to_id is not UNSET:
            field_dict["AttachToId"] = attach_to_id
        if retention_days is not UNSET:
            field_dict["RetentionDays"] = retention_days

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

        def _parse_media_type(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        media_type = _parse_media_type(d.pop("MediaType", UNSET))

        def _parse_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        text = _parse_text(d.pop("Text", UNSET))

        def _parse_content_base_64(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        content_base_64 = _parse_content_base_64(d.pop("ContentBase64", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_attach_to(data: object) -> ArtifactAttachmentKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                attach_to_type_0 = ArtifactAttachmentKindEnum(data)

                return attach_to_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ArtifactAttachmentKindEnum | None | Unset, data)

        attach_to = _parse_attach_to(d.pop("AttachTo", UNSET))

        def _parse_attach_to_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        attach_to_id = _parse_attach_to_id(d.pop("AttachToId", UNSET))

        def _parse_retention_days(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        retention_days = _parse_retention_days(d.pop("RetentionDays", UNSET))

        artifact_put_request = cls(
            name=name,
            media_type=media_type,
            text=text,
            content_base_64=content_base_64,
            mission_id=mission_id,
            attach_to=attach_to,
            attach_to_id=attach_to_id,
            retention_days=retention_days,
        )

        artifact_put_request.additional_properties = d
        return artifact_put_request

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
