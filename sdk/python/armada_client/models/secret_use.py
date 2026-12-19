from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.secret_delivery_mode_enum import SecretDeliveryModeEnum
from ..models.secret_run_kind_enum import SecretRunKindEnum
from ..models.work_trigger_kind_enum import WorkTriggerKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="SecretUse")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "GrantId",
    "SecretId",
    "SecretName",
    "RunKind",
    "RunId",
    "DeliveryMode",
    "CreatedUtc",
    "MissionId",
    "VesselId",
    "RegistryId",
    "HarborId",
    "VariableName",
    "ToolServerId",
    "EndedUtc",
    "EmployeeId",
    "RevisionId",
    "ExecutiveId",
    "LineageId",
    "ObjectiveId",
    "Duty",
    "TriggerKind",
    "LoginId",
)


@_attrs_define
class SecretUse:
    """
    Attributes:
        id (str):
        tenant_id (str):
        grant_id (str):
        secret_id (str):
        secret_name (str):
        run_kind (SecretRunKindEnum):
        run_id (str):
        delivery_mode (SecretDeliveryModeEnum):
        created_utc (datetime.datetime):
        mission_id (None | str | Unset):
        vessel_id (None | str | Unset):
        registry_id (None | str | Unset):
        harbor_id (None | str | Unset):
        variable_name (None | str | Unset):
        tool_server_id (None | str | Unset):
        ended_utc (datetime.datetime | None | Unset):
        employee_id (None | str | Unset):
        revision_id (None | str | Unset):
        executive_id (None | str | Unset):
        lineage_id (None | str | Unset):
        objective_id (None | str | Unset):
        duty (DutyEnum | None | Unset):
        trigger_kind (None | Unset | WorkTriggerKindEnum):
        login_id (None | str | Unset):
    """

    id: str
    tenant_id: str
    grant_id: str
    secret_id: str
    secret_name: str
    run_kind: SecretRunKindEnum
    run_id: str
    delivery_mode: SecretDeliveryModeEnum
    created_utc: datetime.datetime
    mission_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    registry_id: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    variable_name: None | str | Unset = UNSET
    tool_server_id: None | str | Unset = UNSET
    ended_utc: datetime.datetime | None | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    revision_id: None | str | Unset = UNSET
    executive_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    objective_id: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    trigger_kind: None | Unset | WorkTriggerKindEnum = UNSET
    login_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        grant_id = self.grant_id

        secret_id = self.secret_id

        secret_name = self.secret_name

        run_kind = self.run_kind.value

        run_id = self.run_id

        delivery_mode = self.delivery_mode.value

        created_utc = utc_text(self.created_utc)

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        registry_id: None | str | Unset
        if isinstance(self.registry_id, Unset):
            registry_id = UNSET
        else:
            registry_id = self.registry_id

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        variable_name: None | str | Unset
        if isinstance(self.variable_name, Unset):
            variable_name = UNSET
        else:
            variable_name = self.variable_name

        tool_server_id: None | str | Unset
        if isinstance(self.tool_server_id, Unset):
            tool_server_id = UNSET
        else:
            tool_server_id = self.tool_server_id

        ended_utc: None | str | Unset
        if isinstance(self.ended_utc, Unset):
            ended_utc = UNSET
        elif isinstance(self.ended_utc, datetime.datetime):
            ended_utc = utc_text(self.ended_utc)
        else:
            ended_utc = self.ended_utc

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

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        objective_id: None | str | Unset
        if isinstance(self.objective_id, Unset):
            objective_id = UNSET
        else:
            objective_id = self.objective_id

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        trigger_kind: None | str | Unset
        if isinstance(self.trigger_kind, Unset):
            trigger_kind = UNSET
        elif isinstance(self.trigger_kind, WorkTriggerKindEnum):
            trigger_kind = self.trigger_kind.value
        else:
            trigger_kind = self.trigger_kind

        login_id: None | str | Unset
        if isinstance(self.login_id, Unset):
            login_id = UNSET
        else:
            login_id = self.login_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "GrantId": grant_id,
                "SecretId": secret_id,
                "SecretName": secret_name,
                "RunKind": run_kind,
                "RunId": run_id,
                "DeliveryMode": delivery_mode,
                "CreatedUtc": created_utc,
            }
        )
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if registry_id is not UNSET:
            field_dict["RegistryId"] = registry_id
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if variable_name is not UNSET:
            field_dict["VariableName"] = variable_name
        if tool_server_id is not UNSET:
            field_dict["ToolServerId"] = tool_server_id
        if ended_utc is not UNSET:
            field_dict["EndedUtc"] = ended_utc
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if revision_id is not UNSET:
            field_dict["RevisionId"] = revision_id
        if executive_id is not UNSET:
            field_dict["ExecutiveId"] = executive_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if objective_id is not UNSET:
            field_dict["ObjectiveId"] = objective_id
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if trigger_kind is not UNSET:
            field_dict["TriggerKind"] = trigger_kind
        if login_id is not UNSET:
            field_dict["LoginId"] = login_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        grant_id = d.pop("GrantId")

        secret_id = d.pop("SecretId")

        secret_name = d.pop("SecretName")

        run_kind = SecretRunKindEnum(d.pop("RunKind"))

        run_id = d.pop("RunId")

        delivery_mode = SecretDeliveryModeEnum(d.pop("DeliveryMode"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_registry_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        registry_id = _parse_registry_id(d.pop("RegistryId", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_variable_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        variable_name = _parse_variable_name(d.pop("VariableName", UNSET))

        def _parse_tool_server_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tool_server_id = _parse_tool_server_id(d.pop("ToolServerId", UNSET))

        def _parse_ended_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                ended_utc_type_0 = datetime.datetime.fromisoformat(data)

                return ended_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        ended_utc = _parse_ended_utc(d.pop("EndedUtc", UNSET))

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

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_objective_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        objective_id = _parse_objective_id(d.pop("ObjectiveId", UNSET))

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

        def _parse_trigger_kind(data: object) -> None | Unset | WorkTriggerKindEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                trigger_kind_type_0 = WorkTriggerKindEnum(data)

                return trigger_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | WorkTriggerKindEnum, data)

        trigger_kind = _parse_trigger_kind(d.pop("TriggerKind", UNSET))

        def _parse_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        login_id = _parse_login_id(d.pop("LoginId", UNSET))

        secret_use = cls(
            id=id,
            tenant_id=tenant_id,
            grant_id=grant_id,
            secret_id=secret_id,
            secret_name=secret_name,
            run_kind=run_kind,
            run_id=run_id,
            delivery_mode=delivery_mode,
            created_utc=created_utc,
            mission_id=mission_id,
            vessel_id=vessel_id,
            registry_id=registry_id,
            harbor_id=harbor_id,
            variable_name=variable_name,
            tool_server_id=tool_server_id,
            ended_utc=ended_utc,
            employee_id=employee_id,
            revision_id=revision_id,
            executive_id=executive_id,
            lineage_id=lineage_id,
            objective_id=objective_id,
            duty=duty,
            trigger_kind=trigger_kind,
            login_id=login_id,
        )

        secret_use.additional_properties = d
        return secret_use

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
