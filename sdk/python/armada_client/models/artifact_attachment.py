from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.artifact_attachment_kind_enum import ArtifactAttachmentKindEnum
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ArtifactAttachment")

_WIRE_NAMES = camel_names(
    "ArtifactId",
    "TenantId",
    "Kind",
    "TargetId",
    "CreatedUtc",
)


@_attrs_define
class ArtifactAttachment:
    """
    Attributes:
        artifact_id (str):
        tenant_id (str):
        kind (ArtifactAttachmentKindEnum):
        target_id (str):
        created_utc (datetime.datetime):
    """

    artifact_id: str
    tenant_id: str
    kind: ArtifactAttachmentKindEnum
    target_id: str
    created_utc: datetime.datetime
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        artifact_id = self.artifact_id

        tenant_id = self.tenant_id

        kind = self.kind.value

        target_id = self.target_id

        created_utc = utc_text(self.created_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ArtifactId": artifact_id,
                "TenantId": tenant_id,
                "Kind": kind,
                "TargetId": target_id,
                "CreatedUtc": created_utc,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        artifact_id = d.pop("ArtifactId")

        tenant_id = d.pop("TenantId")

        kind = ArtifactAttachmentKindEnum(d.pop("Kind"))

        target_id = d.pop("TargetId")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        artifact_attachment = cls(
            artifact_id=artifact_id,
            tenant_id=tenant_id,
            kind=kind,
            target_id=target_id,
            created_utc=created_utc,
        )

        artifact_attachment.additional_properties = d
        return artifact_attachment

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
