from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.release_status_enum import ReleaseStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.release_artifact import ReleaseArtifact
    from ..models.release_audit_act import ReleaseAuditAct


T = TypeVar("T", bound="ReleaseAudit")

_WIRE_NAMES = camel_names(
    "ReleaseId",
    "Status",
    "Artifacts",
    "Acts",
    "Missing",
    "Truncated",
    "GeneratedUtc",
    "TenantId",
    "VesselId",
    "VesselName",
    "Title",
    "Version",
    "TagName",
    "PublishedUtc",
)


@_attrs_define
class ReleaseAudit:
    """
    Attributes:
        release_id (str):
        status (ReleaseStatusEnum):
        artifacts (list[ReleaseArtifact]):
        acts (list[ReleaseAuditAct]):
        missing (list[str]):
        truncated (bool):
        generated_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        vessel_id (None | str | Unset):
        vessel_name (None | str | Unset):
        title (None | str | Unset):
        version (None | str | Unset):
        tag_name (None | str | Unset):
        published_utc (datetime.datetime | None | Unset):
    """

    release_id: str
    status: ReleaseStatusEnum
    artifacts: list[ReleaseArtifact]
    acts: list[ReleaseAuditAct]
    missing: list[str]
    truncated: bool
    generated_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    vessel_name: None | str | Unset = UNSET
    title: None | str | Unset = UNSET
    version: None | str | Unset = UNSET
    tag_name: None | str | Unset = UNSET
    published_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        release_id = self.release_id

        status = self.status.value

        artifacts = []
        for artifacts_item_data in self.artifacts:
            artifacts_item = artifacts_item_data.to_dict()
            artifacts.append(artifacts_item)

        acts = []
        for acts_item_data in self.acts:
            acts_item = acts_item_data.to_dict()
            acts.append(acts_item)

        missing = self.missing

        truncated = self.truncated

        generated_utc = utc_text(self.generated_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        vessel_name: None | str | Unset
        if isinstance(self.vessel_name, Unset):
            vessel_name = UNSET
        else:
            vessel_name = self.vessel_name

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        version: None | str | Unset
        if isinstance(self.version, Unset):
            version = UNSET
        else:
            version = self.version

        tag_name: None | str | Unset
        if isinstance(self.tag_name, Unset):
            tag_name = UNSET
        else:
            tag_name = self.tag_name

        published_utc: None | str | Unset
        if isinstance(self.published_utc, Unset):
            published_utc = UNSET
        elif isinstance(self.published_utc, datetime.datetime):
            published_utc = utc_text(self.published_utc)
        else:
            published_utc = self.published_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ReleaseId": release_id,
                "Status": status,
                "Artifacts": artifacts,
                "Acts": acts,
                "Missing": missing,
                "Truncated": truncated,
                "GeneratedUtc": generated_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if vessel_name is not UNSET:
            field_dict["VesselName"] = vessel_name
        if title is not UNSET:
            field_dict["Title"] = title
        if version is not UNSET:
            field_dict["Version"] = version
        if tag_name is not UNSET:
            field_dict["TagName"] = tag_name
        if published_utc is not UNSET:
            field_dict["PublishedUtc"] = published_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.release_artifact import ReleaseArtifact  # noqa: PLC0415
        from ..models.release_audit_act import ReleaseAuditAct  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        release_id = d.pop("ReleaseId")

        status = ReleaseStatusEnum(d.pop("Status"))

        artifacts = []
        _artifacts = d.pop("Artifacts")
        for artifacts_item_data in _artifacts:
            artifacts_item = ReleaseArtifact.from_dict(artifacts_item_data)

            artifacts.append(artifacts_item)

        acts = []
        _acts = d.pop("Acts")
        for acts_item_data in _acts:
            acts_item = ReleaseAuditAct.from_dict(acts_item_data)

            acts.append(acts_item)

        missing = cast(list[str], d.pop("Missing"))

        truncated = d.pop("Truncated")

        generated_utc = datetime.datetime.fromisoformat(d.pop("GeneratedUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_vessel_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_name = _parse_vessel_name(d.pop("VesselName", UNSET))

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        version = _parse_version(d.pop("Version", UNSET))

        def _parse_tag_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tag_name = _parse_tag_name(d.pop("TagName", UNSET))

        def _parse_published_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                published_utc_type_0 = datetime.datetime.fromisoformat(data)

                return published_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        published_utc = _parse_published_utc(d.pop("PublishedUtc", UNSET))

        release_audit = cls(
            release_id=release_id,
            status=status,
            artifacts=artifacts,
            acts=acts,
            missing=missing,
            truncated=truncated,
            generated_utc=generated_utc,
            tenant_id=tenant_id,
            vessel_id=vessel_id,
            vessel_name=vessel_name,
            title=title,
            version=version,
            tag_name=tag_name,
            published_utc=published_utc,
        )

        release_audit.additional_properties = d
        return release_audit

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
