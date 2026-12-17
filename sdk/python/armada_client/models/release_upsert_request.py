from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.release_status_enum import ReleaseStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ReleaseUpsertRequest")

_WIRE_NAMES = camel_names(
    "VesselId",
    "WorkflowProfileId",
    "Title",
    "Version",
    "TagName",
    "Summary",
    "Notes",
    "Status",
    "VoyageIds",
    "MissionIds",
    "CheckRunIds",
    "ObjectiveIds",
)


@_attrs_define
class ReleaseUpsertRequest:
    """
    Attributes:
        vessel_id (None | str | Unset):
        workflow_profile_id (None | str | Unset):
        title (None | str | Unset):
        version (None | str | Unset):
        tag_name (None | str | Unset):
        summary (None | str | Unset):
        notes (None | str | Unset):
        status (None | ReleaseStatusEnum | Unset):
        voyage_ids (list[str] | Unset):
        mission_ids (list[str] | Unset):
        check_run_ids (list[str] | Unset):
        objective_ids (list[str] | Unset):
    """

    vessel_id: None | str | Unset = UNSET
    workflow_profile_id: None | str | Unset = UNSET
    title: None | str | Unset = UNSET
    version: None | str | Unset = UNSET
    tag_name: None | str | Unset = UNSET
    summary: None | str | Unset = UNSET
    notes: None | str | Unset = UNSET
    status: None | ReleaseStatusEnum | Unset = UNSET
    voyage_ids: list[str] | Unset = UNSET
    mission_ids: list[str] | Unset = UNSET
    check_run_ids: list[str] | Unset = UNSET
    objective_ids: list[str] | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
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

        status: None | str | Unset
        if isinstance(self.status, Unset):
            status = UNSET
        elif isinstance(self.status, ReleaseStatusEnum):
            status = self.status.value
        else:
            status = self.status

        voyage_ids: list[str] | Unset = UNSET
        if not isinstance(self.voyage_ids, Unset):
            voyage_ids = self.voyage_ids

        mission_ids: list[str] | Unset = UNSET
        if not isinstance(self.mission_ids, Unset):
            mission_ids = self.mission_ids

        check_run_ids: list[str] | Unset = UNSET
        if not isinstance(self.check_run_ids, Unset):
            check_run_ids = self.check_run_ids

        objective_ids: list[str] | Unset = UNSET
        if not isinstance(self.objective_ids, Unset):
            objective_ids = self.objective_ids

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if workflow_profile_id is not UNSET:
            field_dict["WorkflowProfileId"] = workflow_profile_id
        if title is not UNSET:
            field_dict["Title"] = title
        if version is not UNSET:
            field_dict["Version"] = version
        if tag_name is not UNSET:
            field_dict["TagName"] = tag_name
        if summary is not UNSET:
            field_dict["Summary"] = summary
        if notes is not UNSET:
            field_dict["Notes"] = notes
        if status is not UNSET:
            field_dict["Status"] = status
        if voyage_ids is not UNSET:
            field_dict["VoyageIds"] = voyage_ids
        if mission_ids is not UNSET:
            field_dict["MissionIds"] = mission_ids
        if check_run_ids is not UNSET:
            field_dict["CheckRunIds"] = check_run_ids
        if objective_ids is not UNSET:
            field_dict["ObjectiveIds"] = objective_ids

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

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

        def _parse_status(data: object) -> None | ReleaseStatusEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                status_type_0 = ReleaseStatusEnum(data)

                return status_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ReleaseStatusEnum | Unset, data)

        status = _parse_status(d.pop("Status", UNSET))

        voyage_ids = cast(list[str], d.pop("VoyageIds", UNSET))

        mission_ids = cast(list[str], d.pop("MissionIds", UNSET))

        check_run_ids = cast(list[str], d.pop("CheckRunIds", UNSET))

        objective_ids = cast(list[str], d.pop("ObjectiveIds", UNSET))

        release_upsert_request = cls(
            vessel_id=vessel_id,
            workflow_profile_id=workflow_profile_id,
            title=title,
            version=version,
            tag_name=tag_name,
            summary=summary,
            notes=notes,
            status=status,
            voyage_ids=voyage_ids,
            mission_ids=mission_ids,
            check_run_ids=check_run_ids,
            objective_ids=objective_ids,
        )

        release_upsert_request.additional_properties = d
        return release_upsert_request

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
