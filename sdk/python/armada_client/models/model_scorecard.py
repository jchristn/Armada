from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.workspace_kind_enum import WorkspaceKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.model_profile_identity import ModelProfileIdentity
    from ..models.model_scorecard_exclusion import ModelScorecardExclusion
    from ..models.model_scorecard_group import ModelScorecardGroup


T = TypeVar("T", bound="ModelScorecard")

_WIRE_NAMES = camel_names(
    "ProfileId",
    "Identity",
    "EmployeeName",
    "WindowDays",
    "WindowMissions",
    "WindowLimitedBy",
    "WindowStartUtc",
    "WindowEndUtc",
    "Missions",
    "Attempts",
    "Truncated",
    "Exclusions",
    "Groups",
    "TenantId",
    "EmployeeId",
    "Duty",
    "VesselId",
    "WorkspaceKind",
    "OldestCountedUtc",
)


@_attrs_define
class ModelScorecard:
    """
    Attributes:
        profile_id (str):
        identity (ModelProfileIdentity):
        employee_name (str):
        window_days (int):
        window_missions (int):
        window_limited_by (str):
        window_start_utc (datetime.datetime):
        window_end_utc (datetime.datetime):
        missions (int):
        attempts (int):
        truncated (bool):
        exclusions (list[ModelScorecardExclusion]):
        groups (list[ModelScorecardGroup]):
        tenant_id (None | str | Unset):
        employee_id (None | str | Unset):
        duty (DutyEnum | None | Unset):
        vessel_id (None | str | Unset):
        workspace_kind (None | Unset | WorkspaceKindEnum):
        oldest_counted_utc (datetime.datetime | None | Unset):
    """

    profile_id: str
    identity: ModelProfileIdentity
    employee_name: str
    window_days: int
    window_missions: int
    window_limited_by: str
    window_start_utc: datetime.datetime
    window_end_utc: datetime.datetime
    missions: int
    attempts: int
    truncated: bool
    exclusions: list[ModelScorecardExclusion]
    groups: list[ModelScorecardGroup]
    tenant_id: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    workspace_kind: None | Unset | WorkspaceKindEnum = UNSET
    oldest_counted_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        profile_id = self.profile_id

        identity = self.identity.to_dict()

        employee_name = self.employee_name

        window_days = self.window_days

        window_missions = self.window_missions

        window_limited_by = self.window_limited_by

        window_start_utc = utc_text(self.window_start_utc)

        window_end_utc = utc_text(self.window_end_utc)

        missions = self.missions

        attempts = self.attempts

        truncated = self.truncated

        exclusions = []
        for exclusions_item_data in self.exclusions:
            exclusions_item = exclusions_item_data.to_dict()
            exclusions.append(exclusions_item)

        groups = []
        for groups_item_data in self.groups:
            groups_item = groups_item_data.to_dict()
            groups.append(groups_item)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        workspace_kind: None | str | Unset
        if isinstance(self.workspace_kind, Unset):
            workspace_kind = UNSET
        elif isinstance(self.workspace_kind, WorkspaceKindEnum):
            workspace_kind = self.workspace_kind.value
        else:
            workspace_kind = self.workspace_kind

        oldest_counted_utc: None | str | Unset
        if isinstance(self.oldest_counted_utc, Unset):
            oldest_counted_utc = UNSET
        elif isinstance(self.oldest_counted_utc, datetime.datetime):
            oldest_counted_utc = utc_text(self.oldest_counted_utc)
        else:
            oldest_counted_utc = self.oldest_counted_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ProfileId": profile_id,
                "Identity": identity,
                "EmployeeName": employee_name,
                "WindowDays": window_days,
                "WindowMissions": window_missions,
                "WindowLimitedBy": window_limited_by,
                "WindowStartUtc": window_start_utc,
                "WindowEndUtc": window_end_utc,
                "Missions": missions,
                "Attempts": attempts,
                "Truncated": truncated,
                "Exclusions": exclusions,
                "Groups": groups,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if workspace_kind is not UNSET:
            field_dict["WorkspaceKind"] = workspace_kind
        if oldest_counted_utc is not UNSET:
            field_dict["OldestCountedUtc"] = oldest_counted_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.model_profile_identity import ModelProfileIdentity  # noqa: PLC0415
        from ..models.model_scorecard_exclusion import ModelScorecardExclusion  # noqa: PLC0415
        from ..models.model_scorecard_group import ModelScorecardGroup  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        profile_id = d.pop("ProfileId")

        identity = ModelProfileIdentity.from_dict(d.pop("Identity"))

        employee_name = d.pop("EmployeeName")

        window_days = d.pop("WindowDays")

        window_missions = d.pop("WindowMissions")

        window_limited_by = d.pop("WindowLimitedBy")

        window_start_utc = datetime.datetime.fromisoformat(d.pop("WindowStartUtc"))

        window_end_utc = datetime.datetime.fromisoformat(d.pop("WindowEndUtc"))

        missions = d.pop("Missions")

        attempts = d.pop("Attempts")

        truncated = d.pop("Truncated")

        exclusions = []
        _exclusions = d.pop("Exclusions")
        for exclusions_item_data in _exclusions:
            exclusions_item = ModelScorecardExclusion.from_dict(exclusions_item_data)

            exclusions.append(exclusions_item)

        groups = []
        _groups = d.pop("Groups")
        for groups_item_data in _groups:
            groups_item = ModelScorecardGroup.from_dict(groups_item_data)

            groups.append(groups_item)

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_duty(data: object) -> DutyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                duty_type_0 = DutyEnum(data)

                return duty_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DutyEnum | None | Unset, data)

        duty = _parse_duty(d.pop("Duty", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_workspace_kind(data: object) -> None | Unset | WorkspaceKindEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                workspace_kind_type_0 = WorkspaceKindEnum(data)

                return workspace_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | WorkspaceKindEnum, data)

        workspace_kind = _parse_workspace_kind(d.pop("WorkspaceKind", UNSET))

        def _parse_oldest_counted_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                oldest_counted_utc_type_0 = datetime.datetime.fromisoformat(data)

                return oldest_counted_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        oldest_counted_utc = _parse_oldest_counted_utc(d.pop("OldestCountedUtc", UNSET))

        model_scorecard = cls(
            profile_id=profile_id,
            identity=identity,
            employee_name=employee_name,
            window_days=window_days,
            window_missions=window_missions,
            window_limited_by=window_limited_by,
            window_start_utc=window_start_utc,
            window_end_utc=window_end_utc,
            missions=missions,
            attempts=attempts,
            truncated=truncated,
            exclusions=exclusions,
            groups=groups,
            tenant_id=tenant_id,
            employee_id=employee_id,
            duty=duty,
            vessel_id=vessel_id,
            workspace_kind=workspace_kind,
            oldest_counted_utc=oldest_counted_utc,
        )

        model_scorecard.additional_properties = d
        return model_scorecard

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
