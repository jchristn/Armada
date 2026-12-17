from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.environment_kind_enum import EnvironmentKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.deployment_verification_definition import DeploymentVerificationDefinition


T = TypeVar("T", bound="DeploymentEnvironment")

_WIRE_NAMES = camel_names(
    "Id",
    "Name",
    "Kind",
    "VerificationDefinitions",
    "RolloutMonitoringWindowMinutes",
    "RolloutMonitoringIntervalSeconds",
    "AlertOnRegression",
    "RequiresApproval",
    "IsDefault",
    "Active",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "VesselId",
    "Description",
    "ConfigurationSource",
    "BaseUrl",
    "HealthEndpoint",
    "AccessNotes",
    "DeploymentRules",
)


@_attrs_define
class DeploymentEnvironment:
    """
    Attributes:
        id (str):
        name (str):
        kind (EnvironmentKindEnum):
        verification_definitions (list[DeploymentVerificationDefinition]):
        rollout_monitoring_window_minutes (int):
        rollout_monitoring_interval_seconds (int):
        alert_on_regression (bool):
        requires_approval (bool):
        is_default (bool):
        active (bool):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        vessel_id (None | str | Unset):
        description (None | str | Unset):
        configuration_source (None | str | Unset):
        base_url (None | str | Unset):
        health_endpoint (None | str | Unset):
        access_notes (None | str | Unset):
        deployment_rules (None | str | Unset):
    """

    id: str
    name: str
    kind: EnvironmentKindEnum
    verification_definitions: list[DeploymentVerificationDefinition]
    rollout_monitoring_window_minutes: int
    rollout_monitoring_interval_seconds: int
    alert_on_regression: bool
    requires_approval: bool
    is_default: bool
    active: bool
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    configuration_source: None | str | Unset = UNSET
    base_url: None | str | Unset = UNSET
    health_endpoint: None | str | Unset = UNSET
    access_notes: None | str | Unset = UNSET
    deployment_rules: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        name = self.name

        kind = self.kind.value

        verification_definitions = []
        for verification_definitions_item_data in self.verification_definitions:
            verification_definitions_item = verification_definitions_item_data.to_dict()
            verification_definitions.append(verification_definitions_item)

        rollout_monitoring_window_minutes = self.rollout_monitoring_window_minutes

        rollout_monitoring_interval_seconds = self.rollout_monitoring_interval_seconds

        alert_on_regression = self.alert_on_regression

        requires_approval = self.requires_approval

        is_default = self.is_default

        active = self.active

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

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        configuration_source: None | str | Unset
        if isinstance(self.configuration_source, Unset):
            configuration_source = UNSET
        else:
            configuration_source = self.configuration_source

        base_url: None | str | Unset
        if isinstance(self.base_url, Unset):
            base_url = UNSET
        else:
            base_url = self.base_url

        health_endpoint: None | str | Unset
        if isinstance(self.health_endpoint, Unset):
            health_endpoint = UNSET
        else:
            health_endpoint = self.health_endpoint

        access_notes: None | str | Unset
        if isinstance(self.access_notes, Unset):
            access_notes = UNSET
        else:
            access_notes = self.access_notes

        deployment_rules: None | str | Unset
        if isinstance(self.deployment_rules, Unset):
            deployment_rules = UNSET
        else:
            deployment_rules = self.deployment_rules

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Name": name,
                "Kind": kind,
                "VerificationDefinitions": verification_definitions,
                "RolloutMonitoringWindowMinutes": rollout_monitoring_window_minutes,
                "RolloutMonitoringIntervalSeconds": rollout_monitoring_interval_seconds,
                "AlertOnRegression": alert_on_regression,
                "RequiresApproval": requires_approval,
                "IsDefault": is_default,
                "Active": active,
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
        if description is not UNSET:
            field_dict["Description"] = description
        if configuration_source is not UNSET:
            field_dict["ConfigurationSource"] = configuration_source
        if base_url is not UNSET:
            field_dict["BaseUrl"] = base_url
        if health_endpoint is not UNSET:
            field_dict["HealthEndpoint"] = health_endpoint
        if access_notes is not UNSET:
            field_dict["AccessNotes"] = access_notes
        if deployment_rules is not UNSET:
            field_dict["DeploymentRules"] = deployment_rules

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.deployment_verification_definition import DeploymentVerificationDefinition  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        name = d.pop("Name")

        kind = EnvironmentKindEnum(d.pop("Kind"))

        verification_definitions = []
        _verification_definitions = d.pop("VerificationDefinitions")
        for verification_definitions_item_data in _verification_definitions:
            verification_definitions_item = DeploymentVerificationDefinition.from_dict(
                verification_definitions_item_data
            )

            verification_definitions.append(verification_definitions_item)

        rollout_monitoring_window_minutes = d.pop("RolloutMonitoringWindowMinutes")

        rollout_monitoring_interval_seconds = d.pop("RolloutMonitoringIntervalSeconds")

        alert_on_regression = d.pop("AlertOnRegression")

        requires_approval = d.pop("RequiresApproval")

        is_default = d.pop("IsDefault")

        active = d.pop("Active")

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

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_configuration_source(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        configuration_source = _parse_configuration_source(d.pop("ConfigurationSource", UNSET))

        def _parse_base_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        base_url = _parse_base_url(d.pop("BaseUrl", UNSET))

        def _parse_health_endpoint(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        health_endpoint = _parse_health_endpoint(d.pop("HealthEndpoint", UNSET))

        def _parse_access_notes(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        access_notes = _parse_access_notes(d.pop("AccessNotes", UNSET))

        def _parse_deployment_rules(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        deployment_rules = _parse_deployment_rules(d.pop("DeploymentRules", UNSET))

        deployment_environment = cls(
            id=id,
            name=name,
            kind=kind,
            verification_definitions=verification_definitions,
            rollout_monitoring_window_minutes=rollout_monitoring_window_minutes,
            rollout_monitoring_interval_seconds=rollout_monitoring_interval_seconds,
            alert_on_regression=alert_on_regression,
            requires_approval=requires_approval,
            is_default=is_default,
            active=active,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            vessel_id=vessel_id,
            description=description,
            configuration_source=configuration_source,
            base_url=base_url,
            health_endpoint=health_endpoint,
            access_notes=access_notes,
            deployment_rules=deployment_rules,
        )

        deployment_environment.additional_properties = d
        return deployment_environment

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
