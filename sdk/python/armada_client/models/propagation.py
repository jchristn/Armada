from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.propagation_state_enum import PropagationStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.propagation_target import PropagationTarget


T = TypeVar("T", bound="Propagation")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "ReleaseId",
    "SourceVesselId",
    "SourceVesselName",
    "Packages",
    "State",
    "CauseLineageId",
    "RootLineageId",
    "Hop",
    "Depth",
    "BatchWidth",
    "TargetCount",
    "LeftForPersonCount",
    "Targets",
    "CreatedUtc",
    "LastUpdateUtc",
    "Version",
    "Message",
    "EmployeeId",
    "RevisionId",
    "ExecutiveId",
    "UserId",
    "CompletedUtc",
)


@_attrs_define
class Propagation:
    """
    Attributes:
        id (str):
        tenant_id (str):
        release_id (str):
        source_vessel_id (str):
        source_vessel_name (str):
        packages (list[str]):
        state (PropagationStateEnum):
        cause_lineage_id (str):
        root_lineage_id (str):
        hop (int):
        depth (int):
        batch_width (int):
        target_count (int):
        left_for_person_count (int):
        targets (list[PropagationTarget]):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        version (None | str | Unset):
        message (None | str | Unset):
        employee_id (None | str | Unset):
        revision_id (None | str | Unset):
        executive_id (None | str | Unset):
        user_id (None | str | Unset):
        completed_utc (datetime.datetime | None | Unset):
    """

    id: str
    tenant_id: str
    release_id: str
    source_vessel_id: str
    source_vessel_name: str
    packages: list[str]
    state: PropagationStateEnum
    cause_lineage_id: str
    root_lineage_id: str
    hop: int
    depth: int
    batch_width: int
    target_count: int
    left_for_person_count: int
    targets: list[PropagationTarget]
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    version: None | str | Unset = UNSET
    message: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    revision_id: None | str | Unset = UNSET
    executive_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        release_id = self.release_id

        source_vessel_id = self.source_vessel_id

        source_vessel_name = self.source_vessel_name

        packages = self.packages

        state = self.state.value

        cause_lineage_id = self.cause_lineage_id

        root_lineage_id = self.root_lineage_id

        hop = self.hop

        depth = self.depth

        batch_width = self.batch_width

        target_count = self.target_count

        left_for_person_count = self.left_for_person_count

        targets = []
        for targets_item_data in self.targets:
            targets_item = targets_item_data.to_dict()
            targets.append(targets_item)

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        version: None | str | Unset
        if isinstance(self.version, Unset):
            version = UNSET
        else:
            version = self.version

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

        revision_id: None | str | Unset
        if isinstance(self.revision_id, Unset):
            revision_id = UNSET
        else:
            revision_id = self.revision_id

        executive_id: None | str | Unset
        if isinstance(self.executive_id, Unset):
            executive_id = UNSET
        else:
            executive_id = self.executive_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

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
                "TenantId": tenant_id,
                "ReleaseId": release_id,
                "SourceVesselId": source_vessel_id,
                "SourceVesselName": source_vessel_name,
                "Packages": packages,
                "State": state,
                "CauseLineageId": cause_lineage_id,
                "RootLineageId": root_lineage_id,
                "Hop": hop,
                "Depth": depth,
                "BatchWidth": batch_width,
                "TargetCount": target_count,
                "LeftForPersonCount": left_for_person_count,
                "Targets": targets,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if version is not UNSET:
            field_dict["Version"] = version
        if message is not UNSET:
            field_dict["Message"] = message
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if revision_id is not UNSET:
            field_dict["RevisionId"] = revision_id
        if executive_id is not UNSET:
            field_dict["ExecutiveId"] = executive_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.propagation_target import PropagationTarget  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        release_id = d.pop("ReleaseId")

        source_vessel_id = d.pop("SourceVesselId")

        source_vessel_name = d.pop("SourceVesselName")

        packages = cast(list[str], d.pop("Packages"))

        state = PropagationStateEnum(d.pop("State"))

        cause_lineage_id = d.pop("CauseLineageId")

        root_lineage_id = d.pop("RootLineageId")

        hop = d.pop("Hop")

        depth = d.pop("Depth")

        batch_width = d.pop("BatchWidth")

        target_count = d.pop("TargetCount")

        left_for_person_count = d.pop("LeftForPersonCount")

        targets = []
        _targets = d.pop("Targets")
        for targets_item_data in _targets:
            targets_item = PropagationTarget.from_dict(targets_item_data)

            targets.append(targets_item)

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        version = _parse_version(d.pop("Version", UNSET))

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

        def _parse_revision_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        revision_id = _parse_revision_id(d.pop("RevisionId", UNSET))

        def _parse_executive_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        executive_id = _parse_executive_id(d.pop("ExecutiveId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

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

        propagation = cls(
            id=id,
            tenant_id=tenant_id,
            release_id=release_id,
            source_vessel_id=source_vessel_id,
            source_vessel_name=source_vessel_name,
            packages=packages,
            state=state,
            cause_lineage_id=cause_lineage_id,
            root_lineage_id=root_lineage_id,
            hop=hop,
            depth=depth,
            batch_width=batch_width,
            target_count=target_count,
            left_for_person_count=left_for_person_count,
            targets=targets,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            version=version,
            message=message,
            employee_id=employee_id,
            revision_id=revision_id,
            executive_id=executive_id,
            user_id=user_id,
            completed_utc=completed_utc,
        )

        propagation.additional_properties = d
        return propagation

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
