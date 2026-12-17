from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.environment_kind_enum import EnvironmentKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.deployment_verification_definition_input import DeploymentVerificationDefinitionInput


T = TypeVar("T", bound="DeploymentEnvironmentUpsertRequest")

_WIRE_NAMES = camel_names(
    "VesselId",
    "Name",
    "Description",
    "Kind",
    "ConfigurationSource",
    "BaseUrl",
    "HealthEndpoint",
    "AccessNotes",
    "DeploymentRules",
    "VerificationDefinitions",
    "RolloutMonitoringWindowMinutes",
    "RolloutMonitoringIntervalSeconds",
    "AlertOnRegression",
    "RequiresApproval",
    "IsDefault",
    "Active",
)


@_attrs_define
class DeploymentEnvironmentUpsertRequest:
    """
    Attributes:
        vessel_id (None | str | Unset):
        name (None | str | Unset):
        description (None | str | Unset):
        kind (EnvironmentKindEnum | None | Unset):
        configuration_source (None | str | Unset):
        base_url (None | str | Unset):
        health_endpoint (None | str | Unset):
        access_notes (None | str | Unset):
        deployment_rules (None | str | Unset):
        verification_definitions (list[DeploymentVerificationDefinitionInput] | None | Unset):
        rollout_monitoring_window_minutes (int | None | Unset):
        rollout_monitoring_interval_seconds (int | None | Unset):
        alert_on_regression (bool | None | Unset):
        requires_approval (bool | None | Unset):
        is_default (bool | None | Unset):
        active (bool | None | Unset):
    """

    vessel_id: None | str | Unset = UNSET
    name: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    kind: EnvironmentKindEnum | None | Unset = UNSET
    configuration_source: None | str | Unset = UNSET
    base_url: None | str | Unset = UNSET
    health_endpoint: None | str | Unset = UNSET
    access_notes: None | str | Unset = UNSET
    deployment_rules: None | str | Unset = UNSET
    verification_definitions: list[DeploymentVerificationDefinitionInput] | None | Unset = UNSET
    rollout_monitoring_window_minutes: int | None | Unset = UNSET
    rollout_monitoring_interval_seconds: int | None | Unset = UNSET
    alert_on_regression: bool | None | Unset = UNSET
    requires_approval: bool | None | Unset = UNSET
    is_default: bool | None | Unset = UNSET
    active: bool | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        kind: None | str | Unset
        if isinstance(self.kind, Unset):
            kind = UNSET
        elif isinstance(self.kind, EnvironmentKindEnum):
            kind = self.kind.value
        else:
            kind = self.kind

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

        verification_definitions: list[dict[str, Any]] | None | Unset
        if isinstance(self.verification_definitions, Unset):
            verification_definitions = UNSET
        elif isinstance(self.verification_definitions, list):
            verification_definitions = []
            for verification_definitions_type_0_item_data in self.verification_definitions:
                verification_definitions_type_0_item = verification_definitions_type_0_item_data.to_dict()
                verification_definitions.append(verification_definitions_type_0_item)

        else:
            verification_definitions = self.verification_definitions

        rollout_monitoring_window_minutes: int | None | Unset
        if isinstance(self.rollout_monitoring_window_minutes, Unset):
            rollout_monitoring_window_minutes = UNSET
        else:
            rollout_monitoring_window_minutes = self.rollout_monitoring_window_minutes

        rollout_monitoring_interval_seconds: int | None | Unset
        if isinstance(self.rollout_monitoring_interval_seconds, Unset):
            rollout_monitoring_interval_seconds = UNSET
        else:
            rollout_monitoring_interval_seconds = self.rollout_monitoring_interval_seconds

        alert_on_regression: bool | None | Unset
        if isinstance(self.alert_on_regression, Unset):
            alert_on_regression = UNSET
        else:
            alert_on_regression = self.alert_on_regression

        requires_approval: bool | None | Unset
        if isinstance(self.requires_approval, Unset):
            requires_approval = UNSET
        else:
            requires_approval = self.requires_approval

        is_default: bool | None | Unset
        if isinstance(self.is_default, Unset):
            is_default = UNSET
        else:
            is_default = self.is_default

        active: bool | None | Unset
        if isinstance(self.active, Unset):
            active = UNSET
        else:
            active = self.active

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if name is not UNSET:
            field_dict["Name"] = name
        if description is not UNSET:
            field_dict["Description"] = description
        if kind is not UNSET:
            field_dict["Kind"] = kind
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
        if verification_definitions is not UNSET:
            field_dict["VerificationDefinitions"] = verification_definitions
        if rollout_monitoring_window_minutes is not UNSET:
            field_dict["RolloutMonitoringWindowMinutes"] = rollout_monitoring_window_minutes
        if rollout_monitoring_interval_seconds is not UNSET:
            field_dict["RolloutMonitoringIntervalSeconds"] = rollout_monitoring_interval_seconds
        if alert_on_regression is not UNSET:
            field_dict["AlertOnRegression"] = alert_on_regression
        if requires_approval is not UNSET:
            field_dict["RequiresApproval"] = requires_approval
        if is_default is not UNSET:
            field_dict["IsDefault"] = is_default
        if active is not UNSET:
            field_dict["Active"] = active

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.deployment_verification_definition_input import DeploymentVerificationDefinitionInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_kind(data: object) -> EnvironmentKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                kind_type_0 = EnvironmentKindEnum(data)

                return kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(EnvironmentKindEnum | None | Unset, data)

        kind = _parse_kind(d.pop("Kind", UNSET))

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

        def _parse_verification_definitions(data: object) -> list[DeploymentVerificationDefinitionInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                verification_definitions_type_0 = []
                _verification_definitions_type_0 = data
                for verification_definitions_type_0_item_data in _verification_definitions_type_0:
                    verification_definitions_type_0_item = DeploymentVerificationDefinitionInput.from_dict(
                        verification_definitions_type_0_item_data
                    )

                    verification_definitions_type_0.append(verification_definitions_type_0_item)

                return verification_definitions_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[DeploymentVerificationDefinitionInput] | None | Unset, data)

        verification_definitions = _parse_verification_definitions(d.pop("VerificationDefinitions", UNSET))

        def _parse_rollout_monitoring_window_minutes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        rollout_monitoring_window_minutes = _parse_rollout_monitoring_window_minutes(
            d.pop("RolloutMonitoringWindowMinutes", UNSET)
        )

        def _parse_rollout_monitoring_interval_seconds(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        rollout_monitoring_interval_seconds = _parse_rollout_monitoring_interval_seconds(
            d.pop("RolloutMonitoringIntervalSeconds", UNSET)
        )

        def _parse_alert_on_regression(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        alert_on_regression = _parse_alert_on_regression(d.pop("AlertOnRegression", UNSET))

        def _parse_requires_approval(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        requires_approval = _parse_requires_approval(d.pop("RequiresApproval", UNSET))

        def _parse_is_default(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        is_default = _parse_is_default(d.pop("IsDefault", UNSET))

        def _parse_active(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        active = _parse_active(d.pop("Active", UNSET))

        deployment_environment_upsert_request = cls(
            vessel_id=vessel_id,
            name=name,
            description=description,
            kind=kind,
            configuration_source=configuration_source,
            base_url=base_url,
            health_endpoint=health_endpoint,
            access_notes=access_notes,
            deployment_rules=deployment_rules,
            verification_definitions=verification_definitions,
            rollout_monitoring_window_minutes=rollout_monitoring_window_minutes,
            rollout_monitoring_interval_seconds=rollout_monitoring_interval_seconds,
            alert_on_regression=alert_on_regression,
            requires_approval=requires_approval,
            is_default=is_default,
            active=active,
        )

        deployment_environment_upsert_request.additional_properties = d
        return deployment_environment_upsert_request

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
