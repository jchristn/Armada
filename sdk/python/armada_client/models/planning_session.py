from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.planning_session_status_enum import PlanningSessionStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.selected_playbook import SelectedPlaybook


T = TypeVar("T", bound="PlanningSession")

_WIRE_NAMES = camel_names(
    "Id",
    "CaptainId",
    "VesselId",
    "Title",
    "Status",
    "SelectedPlaybooks",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "FleetId",
    "DockId",
    "BranchName",
    "PipelineId",
    "ProcessId",
    "FailureReason",
    "StartedUtc",
    "CompletedUtc",
)


@_attrs_define
class PlanningSession:
    """
    Attributes:
        id (str):
        captain_id (str):
        vessel_id (str):
        title (str):
        status (PlanningSessionStatusEnum):
        selected_playbooks (list[SelectedPlaybook]):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        fleet_id (None | str | Unset):
        dock_id (None | str | Unset):
        branch_name (None | str | Unset):
        pipeline_id (None | str | Unset):
        process_id (int | None | Unset):
        failure_reason (None | str | Unset):
        started_utc (datetime.datetime | None | Unset):
        completed_utc (datetime.datetime | None | Unset):
    """

    id: str
    captain_id: str
    vessel_id: str
    title: str
    status: PlanningSessionStatusEnum
    selected_playbooks: list[SelectedPlaybook]
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    fleet_id: None | str | Unset = UNSET
    dock_id: None | str | Unset = UNSET
    branch_name: None | str | Unset = UNSET
    pipeline_id: None | str | Unset = UNSET
    process_id: int | None | Unset = UNSET
    failure_reason: None | str | Unset = UNSET
    started_utc: datetime.datetime | None | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        captain_id = self.captain_id

        vessel_id = self.vessel_id

        title = self.title

        status = self.status.value

        selected_playbooks = []
        for selected_playbooks_item_data in self.selected_playbooks:
            selected_playbooks_item = selected_playbooks_item_data.to_dict()
            selected_playbooks.append(selected_playbooks_item)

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

        fleet_id: None | str | Unset
        if isinstance(self.fleet_id, Unset):
            fleet_id = UNSET
        else:
            fleet_id = self.fleet_id

        dock_id: None | str | Unset
        if isinstance(self.dock_id, Unset):
            dock_id = UNSET
        else:
            dock_id = self.dock_id

        branch_name: None | str | Unset
        if isinstance(self.branch_name, Unset):
            branch_name = UNSET
        else:
            branch_name = self.branch_name

        pipeline_id: None | str | Unset
        if isinstance(self.pipeline_id, Unset):
            pipeline_id = UNSET
        else:
            pipeline_id = self.pipeline_id

        process_id: int | None | Unset
        if isinstance(self.process_id, Unset):
            process_id = UNSET
        else:
            process_id = self.process_id

        failure_reason: None | str | Unset
        if isinstance(self.failure_reason, Unset):
            failure_reason = UNSET
        else:
            failure_reason = self.failure_reason

        started_utc: None | str | Unset
        if isinstance(self.started_utc, Unset):
            started_utc = UNSET
        elif isinstance(self.started_utc, datetime.datetime):
            started_utc = utc_text(self.started_utc)
        else:
            started_utc = self.started_utc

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
                "Id": id,
                "CaptainId": captain_id,
                "VesselId": vessel_id,
                "Title": title,
                "Status": status,
                "SelectedPlaybooks": selected_playbooks,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if fleet_id is not UNSET:
            field_dict["FleetId"] = fleet_id
        if dock_id is not UNSET:
            field_dict["DockId"] = dock_id
        if branch_name is not UNSET:
            field_dict["BranchName"] = branch_name
        if pipeline_id is not UNSET:
            field_dict["PipelineId"] = pipeline_id
        if process_id is not UNSET:
            field_dict["ProcessId"] = process_id
        if failure_reason is not UNSET:
            field_dict["FailureReason"] = failure_reason
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.selected_playbook import SelectedPlaybook  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        captain_id = d.pop("CaptainId")

        vessel_id = d.pop("VesselId")

        title = d.pop("Title")

        status = PlanningSessionStatusEnum(d.pop("Status"))

        selected_playbooks = []
        _selected_playbooks = d.pop("SelectedPlaybooks")
        for selected_playbooks_item_data in _selected_playbooks:
            selected_playbooks_item = SelectedPlaybook.from_dict(selected_playbooks_item_data)

            selected_playbooks.append(selected_playbooks_item)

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

        def _parse_fleet_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fleet_id = _parse_fleet_id(d.pop("FleetId", UNSET))

        def _parse_dock_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        dock_id = _parse_dock_id(d.pop("DockId", UNSET))

        def _parse_branch_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        branch_name = _parse_branch_name(d.pop("BranchName", UNSET))

        def _parse_pipeline_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pipeline_id = _parse_pipeline_id(d.pop("PipelineId", UNSET))

        def _parse_process_id(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        process_id = _parse_process_id(d.pop("ProcessId", UNSET))

        def _parse_failure_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        failure_reason = _parse_failure_reason(d.pop("FailureReason", UNSET))

        def _parse_started_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                started_utc_type_0 = datetime.datetime.fromisoformat(data)

                return started_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        started_utc = _parse_started_utc(d.pop("StartedUtc", UNSET))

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

        planning_session = cls(
            id=id,
            captain_id=captain_id,
            vessel_id=vessel_id,
            title=title,
            status=status,
            selected_playbooks=selected_playbooks,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            fleet_id=fleet_id,
            dock_id=dock_id,
            branch_name=branch_name,
            pipeline_id=pipeline_id,
            process_id=process_id,
            failure_reason=failure_reason,
            started_utc=started_utc,
            completed_utc=completed_utc,
        )

        planning_session.additional_properties = d
        return planning_session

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
