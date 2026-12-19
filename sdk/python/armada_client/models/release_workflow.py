from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.release_publisher_enum import ReleasePublisherEnum
from ..models.release_workflow_state_enum import ReleaseWorkflowStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ReleaseWorkflow")

_WIRE_NAMES = camel_names(
    "ReleaseId",
    "TenantId",
    "VesselId",
    "Publisher",
    "Version",
    "Commit",
    "TagName",
    "ApprovalId",
    "State",
    "CreatedUtc",
    "LastUpdateUtc",
    "Workflow",
    "RunId",
    "RunUrl",
    "Message",
    "EmployeeId",
    "LineageId",
    "CompletedUtc",
)


@_attrs_define
class ReleaseWorkflow:
    """
    Attributes:
        release_id (str):
        tenant_id (str):
        vessel_id (str):
        publisher (ReleasePublisherEnum):
        version (str):
        commit (str):
        tag_name (str):
        approval_id (str):
        state (ReleaseWorkflowStateEnum):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        workflow (None | str | Unset):
        run_id (int | None | Unset):
        run_url (None | str | Unset):
        message (None | str | Unset):
        employee_id (None | str | Unset):
        lineage_id (None | str | Unset):
        completed_utc (datetime.datetime | None | Unset):
    """

    release_id: str
    tenant_id: str
    vessel_id: str
    publisher: ReleasePublisherEnum
    version: str
    commit: str
    tag_name: str
    approval_id: str
    state: ReleaseWorkflowStateEnum
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    workflow: None | str | Unset = UNSET
    run_id: int | None | Unset = UNSET
    run_url: None | str | Unset = UNSET
    message: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        release_id = self.release_id

        tenant_id = self.tenant_id

        vessel_id = self.vessel_id

        publisher = self.publisher.value

        version = self.version

        commit = self.commit

        tag_name = self.tag_name

        approval_id = self.approval_id

        state = self.state.value

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        workflow: None | str | Unset
        if isinstance(self.workflow, Unset):
            workflow = UNSET
        else:
            workflow = self.workflow

        run_id: int | None | Unset
        if isinstance(self.run_id, Unset):
            run_id = UNSET
        else:
            run_id = self.run_id

        run_url: None | str | Unset
        if isinstance(self.run_url, Unset):
            run_url = UNSET
        else:
            run_url = self.run_url

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        completed_utc: None | str | Unset
        if isinstance(self.completed_utc, Unset):
            completed_utc = UNSET
        elif isinstance(self.completed_utc, datetime.datetime):
            completed_utc = utc_text(self.completed_utc)
        else:
            completed_utc = self.completed_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ReleaseId": release_id,
                "TenantId": tenant_id,
                "VesselId": vessel_id,
                "Publisher": publisher,
                "Version": version,
                "Commit": commit,
                "TagName": tag_name,
                "ApprovalId": approval_id,
                "State": state,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if workflow is not UNSET:
            field_dict["Workflow"] = workflow
        if run_id is not UNSET:
            field_dict["RunId"] = run_id
        if run_url is not UNSET:
            field_dict["RunUrl"] = run_url
        if message is not UNSET:
            field_dict["Message"] = message
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        release_id = d.pop("ReleaseId")

        tenant_id = d.pop("TenantId")

        vessel_id = d.pop("VesselId")

        publisher = ReleasePublisherEnum(d.pop("Publisher"))

        version = d.pop("Version")

        commit = d.pop("Commit")

        tag_name = d.pop("TagName")

        approval_id = d.pop("ApprovalId")

        state = ReleaseWorkflowStateEnum(d.pop("State"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_workflow(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        workflow = _parse_workflow(d.pop("Workflow", UNSET))

        def _parse_run_id(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        run_id = _parse_run_id(d.pop("RunId", UNSET))

        def _parse_run_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        run_url = _parse_run_url(d.pop("RunUrl", UNSET))

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_completed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                completed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return completed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        completed_utc = _parse_completed_utc(d.pop("CompletedUtc", UNSET))

        release_workflow = cls(
            release_id=release_id,
            tenant_id=tenant_id,
            vessel_id=vessel_id,
            publisher=publisher,
            version=version,
            commit=commit,
            tag_name=tag_name,
            approval_id=approval_id,
            state=state,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            workflow=workflow,
            run_id=run_id,
            run_url=run_url,
            message=message,
            employee_id=employee_id,
            lineage_id=lineage_id,
            completed_utc=completed_utc,
        )

        release_workflow.additional_properties = d
        return release_workflow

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
