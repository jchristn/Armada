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


T = TypeVar("T", bound="Release")

_WIRE_NAMES = camel_names(
    "Id",
    "Title",
    "Status",
    "VoyageIds",
    "MissionIds",
    "CheckRunIds",
    "Artifacts",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "VesselId",
    "WorkflowProfileId",
    "Version",
    "TagName",
    "Summary",
    "Notes",
    "PublishedUtc",
)


@_attrs_define
class Release:
    """
    Attributes:
        id (str):
        title (str):
        status (ReleaseStatusEnum):
        voyage_ids (list[str]):
        mission_ids (list[str]):
        check_run_ids (list[str]):
        artifacts (list[ReleaseArtifact]):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        vessel_id (None | str | Unset):
        workflow_profile_id (None | str | Unset):
        version (None | str | Unset):
        tag_name (None | str | Unset):
        summary (None | str | Unset):
        notes (None | str | Unset):
        published_utc (datetime.datetime | None | Unset):
    """

    id: str
    title: str
    status: ReleaseStatusEnum
    voyage_ids: list[str]
    mission_ids: list[str]
    check_run_ids: list[str]
    artifacts: list[ReleaseArtifact]
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    workflow_profile_id: None | str | Unset = UNSET
    version: None | str | Unset = UNSET
    tag_name: None | str | Unset = UNSET
    summary: None | str | Unset = UNSET
    notes: None | str | Unset = UNSET
    published_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        title = self.title

        status = self.status.value

        voyage_ids = self.voyage_ids

        mission_ids = self.mission_ids

        check_run_ids = self.check_run_ids

        artifacts = []
        for artifacts_item_data in self.artifacts:
            artifacts_item = artifacts_item_data.to_dict()
            artifacts.append(artifacts_item)

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        workflow_profile_id: None | str | Unset
        if isinstance(self.workflow_profile_id, Unset):
            workflow_profile_id = UNSET
        else:
            workflow_profile_id = self.workflow_profile_id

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

        summary: None | str | Unset
        if isinstance(self.summary, Unset):
            summary = UNSET
        else:
            summary = self.summary

        notes: None | str | Unset
        if isinstance(self.notes, Unset):
            notes = UNSET
        else:
            notes = self.notes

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
                "Id": id,
                "Title": title,
                "Status": status,
                "VoyageIds": voyage_ids,
                "MissionIds": mission_ids,
                "CheckRunIds": check_run_ids,
                "Artifacts": artifacts,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if workflow_profile_id is not UNSET:
            field_dict["WorkflowProfileId"] = workflow_profile_id
        if version is not UNSET:
            field_dict["Version"] = version
        if tag_name is not UNSET:
            field_dict["TagName"] = tag_name
        if summary is not UNSET:
            field_dict["Summary"] = summary
        if notes is not UNSET:
            field_dict["Notes"] = notes
        if published_utc is not UNSET:
            field_dict["PublishedUtc"] = published_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.release_artifact import ReleaseArtifact  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        title = d.pop("Title")

        status = ReleaseStatusEnum(d.pop("Status"))

        voyage_ids = cast(list[str], d.pop("VoyageIds"))

        mission_ids = cast(list[str], d.pop("MissionIds"))

        check_run_ids = cast(list[str], d.pop("CheckRunIds"))

        artifacts = []
        _artifacts = d.pop("Artifacts")
        for artifacts_item_data in _artifacts:
            artifacts_item = ReleaseArtifact.from_dict(artifacts_item_data)

            artifacts.append(artifacts_item)

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_workflow_profile_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        workflow_profile_id = _parse_workflow_profile_id(d.pop("WorkflowProfileId", UNSET))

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

        def _parse_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary = _parse_summary(d.pop("Summary", UNSET))

        def _parse_notes(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        notes = _parse_notes(d.pop("Notes", UNSET))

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

        release = cls(
            id=id,
            title=title,
            status=status,
            voyage_ids=voyage_ids,
            mission_ids=mission_ids,
            check_run_ids=check_run_ids,
            artifacts=artifacts,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            vessel_id=vessel_id,
            workflow_profile_id=workflow_profile_id,
            version=version,
            tag_name=tag_name,
            summary=summary,
            notes=notes,
            published_utc=published_utc,
        )

        release.additional_properties = d
        return release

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
