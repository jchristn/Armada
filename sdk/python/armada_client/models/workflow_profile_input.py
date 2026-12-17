from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.scope_enum import ScopeEnum
from ..models.workflow_profile_scope_enum import WorkflowProfileScopeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.workflow_environment_profile_input import WorkflowEnvironmentProfileInput
    from ..models.workflow_input_reference_input import WorkflowInputReferenceInput


T = TypeVar("T", bound="WorkflowProfileInput")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "UserId",
    "OwnershipScope",
    "Name",
    "Description",
    "Scope",
    "FleetId",
    "VesselId",
    "IsDefault",
    "Active",
    "SourceTemplate",
    "LanguageHints",
    "LintCommand",
    "BuildCommand",
    "UnitTestCommand",
    "AbbreviatedUnitTestCommand",
    "IntegrationTestCommand",
    "E2ETestCommand",
    "MigrationCommand",
    "SecurityScanCommand",
    "PerformanceCommand",
    "PackageCommand",
    "DeploymentVerificationCommand",
    "RollbackVerificationCommand",
    "PublishArtifactCommand",
    "ReleaseVersioningCommand",
    "ChangelogGenerationCommand",
    "RequiredSecrets",
    "RequiredInputs",
    "ExpectedArtifacts",
    "Environments",
    "CreatedUtc",
    "LastUpdateUtc",
)


@_attrs_define
class WorkflowProfileInput:
    """
    Attributes:
        id (str | Unset):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        ownership_scope (ScopeEnum | Unset):
        name (str | Unset):
        description (None | str | Unset):
        scope (WorkflowProfileScopeEnum | Unset):
        fleet_id (None | str | Unset):
        vessel_id (None | str | Unset):
        is_default (bool | Unset):
        active (bool | Unset):
        source_template (None | str | Unset):
        language_hints (list[str] | Unset):
        lint_command (None | str | Unset):
        build_command (None | str | Unset):
        unit_test_command (None | str | Unset):
        abbreviated_unit_test_command (None | str | Unset):
        integration_test_command (None | str | Unset):
        e2e_test_command (None | str | Unset):
        migration_command (None | str | Unset):
        security_scan_command (None | str | Unset):
        performance_command (None | str | Unset):
        package_command (None | str | Unset):
        deployment_verification_command (None | str | Unset):
        rollback_verification_command (None | str | Unset):
        publish_artifact_command (None | str | Unset):
        release_versioning_command (None | str | Unset):
        changelog_generation_command (None | str | Unset):
        required_secrets (list[str] | Unset):
        required_inputs (list[WorkflowInputReferenceInput] | Unset):
        expected_artifacts (list[str] | Unset):
        environments (list[WorkflowEnvironmentProfileInput] | Unset):
        created_utc (datetime.datetime | Unset):
        last_update_utc (datetime.datetime | Unset):
    """

    id: str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    ownership_scope: ScopeEnum | Unset = UNSET
    name: str | Unset = UNSET
    description: None | str | Unset = UNSET
    scope: WorkflowProfileScopeEnum | Unset = UNSET
    fleet_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    is_default: bool | Unset = UNSET
    active: bool | Unset = UNSET
    source_template: None | str | Unset = UNSET
    language_hints: list[str] | Unset = UNSET
    lint_command: None | str | Unset = UNSET
    build_command: None | str | Unset = UNSET
    unit_test_command: None | str | Unset = UNSET
    abbreviated_unit_test_command: None | str | Unset = UNSET
    integration_test_command: None | str | Unset = UNSET
    e2e_test_command: None | str | Unset = UNSET
    migration_command: None | str | Unset = UNSET
    security_scan_command: None | str | Unset = UNSET
    performance_command: None | str | Unset = UNSET
    package_command: None | str | Unset = UNSET
    deployment_verification_command: None | str | Unset = UNSET
    rollback_verification_command: None | str | Unset = UNSET
    publish_artifact_command: None | str | Unset = UNSET
    release_versioning_command: None | str | Unset = UNSET
    changelog_generation_command: None | str | Unset = UNSET
    required_secrets: list[str] | Unset = UNSET
    required_inputs: list[WorkflowInputReferenceInput] | Unset = UNSET
    expected_artifacts: list[str] | Unset = UNSET
    environments: list[WorkflowEnvironmentProfileInput] | Unset = UNSET
    created_utc: datetime.datetime | Unset = UNSET
    last_update_utc: datetime.datetime | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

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

        ownership_scope: str | Unset = UNSET
        if not isinstance(self.ownership_scope, Unset):
            ownership_scope = self.ownership_scope.value

        name = self.name

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        scope: str | Unset = UNSET
        if not isinstance(self.scope, Unset):
            scope = self.scope.value

        fleet_id: None | str | Unset
        if isinstance(self.fleet_id, Unset):
            fleet_id = UNSET
        else:
            fleet_id = self.fleet_id

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        is_default = self.is_default

        active = self.active

        source_template: None | str | Unset
        if isinstance(self.source_template, Unset):
            source_template = UNSET
        else:
            source_template = self.source_template

        language_hints: list[str] | Unset = UNSET
        if not isinstance(self.language_hints, Unset):
            language_hints = self.language_hints

        lint_command: None | str | Unset
        if isinstance(self.lint_command, Unset):
            lint_command = UNSET
        else:
            lint_command = self.lint_command

        build_command: None | str | Unset
        if isinstance(self.build_command, Unset):
            build_command = UNSET
        else:
            build_command = self.build_command

        unit_test_command: None | str | Unset
        if isinstance(self.unit_test_command, Unset):
            unit_test_command = UNSET
        else:
            unit_test_command = self.unit_test_command

        abbreviated_unit_test_command: None | str | Unset
        if isinstance(self.abbreviated_unit_test_command, Unset):
            abbreviated_unit_test_command = UNSET
        else:
            abbreviated_unit_test_command = self.abbreviated_unit_test_command

        integration_test_command: None | str | Unset
        if isinstance(self.integration_test_command, Unset):
            integration_test_command = UNSET
        else:
            integration_test_command = self.integration_test_command

        e2e_test_command: None | str | Unset
        if isinstance(self.e2e_test_command, Unset):
            e2e_test_command = UNSET
        else:
            e2e_test_command = self.e2e_test_command

        migration_command: None | str | Unset
        if isinstance(self.migration_command, Unset):
            migration_command = UNSET
        else:
            migration_command = self.migration_command

        security_scan_command: None | str | Unset
        if isinstance(self.security_scan_command, Unset):
            security_scan_command = UNSET
        else:
            security_scan_command = self.security_scan_command

        performance_command: None | str | Unset
        if isinstance(self.performance_command, Unset):
            performance_command = UNSET
        else:
            performance_command = self.performance_command

        package_command: None | str | Unset
        if isinstance(self.package_command, Unset):
            package_command = UNSET
        else:
            package_command = self.package_command

        deployment_verification_command: None | str | Unset
        if isinstance(self.deployment_verification_command, Unset):
            deployment_verification_command = UNSET
        else:
            deployment_verification_command = self.deployment_verification_command

        rollback_verification_command: None | str | Unset
        if isinstance(self.rollback_verification_command, Unset):
            rollback_verification_command = UNSET
        else:
            rollback_verification_command = self.rollback_verification_command

        publish_artifact_command: None | str | Unset
        if isinstance(self.publish_artifact_command, Unset):
            publish_artifact_command = UNSET
        else:
            publish_artifact_command = self.publish_artifact_command

        release_versioning_command: None | str | Unset
        if isinstance(self.release_versioning_command, Unset):
            release_versioning_command = UNSET
        else:
            release_versioning_command = self.release_versioning_command

        changelog_generation_command: None | str | Unset
        if isinstance(self.changelog_generation_command, Unset):
            changelog_generation_command = UNSET
        else:
            changelog_generation_command = self.changelog_generation_command

        required_secrets: list[str] | Unset = UNSET
        if not isinstance(self.required_secrets, Unset):
            required_secrets = self.required_secrets

        required_inputs: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.required_inputs, Unset):
            required_inputs = []
            for required_inputs_item_data in self.required_inputs:
                required_inputs_item = required_inputs_item_data.to_dict()
                required_inputs.append(required_inputs_item)

        expected_artifacts: list[str] | Unset = UNSET
        if not isinstance(self.expected_artifacts, Unset):
            expected_artifacts = self.expected_artifacts

        environments: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.environments, Unset):
            environments = []
            for environments_item_data in self.environments:
                environments_item = environments_item_data.to_dict()
                environments.append(environments_item)

        created_utc: str | Unset = UNSET
        if not isinstance(self.created_utc, Unset):
            created_utc = utc_text(self.created_utc)

        last_update_utc: str | Unset = UNSET
        if not isinstance(self.last_update_utc, Unset):
            last_update_utc = utc_text(self.last_update_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if id is not UNSET:
            field_dict["Id"] = id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if ownership_scope is not UNSET:
            field_dict["OwnershipScope"] = ownership_scope
        if name is not UNSET:
            field_dict["Name"] = name
        if description is not UNSET:
            field_dict["Description"] = description
        if scope is not UNSET:
            field_dict["Scope"] = scope
        if fleet_id is not UNSET:
            field_dict["FleetId"] = fleet_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if is_default is not UNSET:
            field_dict["IsDefault"] = is_default
        if active is not UNSET:
            field_dict["Active"] = active
        if source_template is not UNSET:
            field_dict["SourceTemplate"] = source_template
        if language_hints is not UNSET:
            field_dict["LanguageHints"] = language_hints
        if lint_command is not UNSET:
            field_dict["LintCommand"] = lint_command
        if build_command is not UNSET:
            field_dict["BuildCommand"] = build_command
        if unit_test_command is not UNSET:
            field_dict["UnitTestCommand"] = unit_test_command
        if abbreviated_unit_test_command is not UNSET:
            field_dict["AbbreviatedUnitTestCommand"] = abbreviated_unit_test_command
        if integration_test_command is not UNSET:
            field_dict["IntegrationTestCommand"] = integration_test_command
        if e2e_test_command is not UNSET:
            field_dict["E2ETestCommand"] = e2e_test_command
        if migration_command is not UNSET:
            field_dict["MigrationCommand"] = migration_command
        if security_scan_command is not UNSET:
            field_dict["SecurityScanCommand"] = security_scan_command
        if performance_command is not UNSET:
            field_dict["PerformanceCommand"] = performance_command
        if package_command is not UNSET:
            field_dict["PackageCommand"] = package_command
        if deployment_verification_command is not UNSET:
            field_dict["DeploymentVerificationCommand"] = deployment_verification_command
        if rollback_verification_command is not UNSET:
            field_dict["RollbackVerificationCommand"] = rollback_verification_command
        if publish_artifact_command is not UNSET:
            field_dict["PublishArtifactCommand"] = publish_artifact_command
        if release_versioning_command is not UNSET:
            field_dict["ReleaseVersioningCommand"] = release_versioning_command
        if changelog_generation_command is not UNSET:
            field_dict["ChangelogGenerationCommand"] = changelog_generation_command
        if required_secrets is not UNSET:
            field_dict["RequiredSecrets"] = required_secrets
        if required_inputs is not UNSET:
            field_dict["RequiredInputs"] = required_inputs
        if expected_artifacts is not UNSET:
            field_dict["ExpectedArtifacts"] = expected_artifacts
        if environments is not UNSET:
            field_dict["Environments"] = environments
        if created_utc is not UNSET:
            field_dict["CreatedUtc"] = created_utc
        if last_update_utc is not UNSET:
            field_dict["LastUpdateUtc"] = last_update_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.workflow_environment_profile_input import WorkflowEnvironmentProfileInput  # noqa: PLC0415
        from ..models.workflow_input_reference_input import WorkflowInputReferenceInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id", UNSET)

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

        _ownership_scope = d.pop("OwnershipScope", UNSET)
        ownership_scope: ScopeEnum | Unset
        if isinstance(_ownership_scope, Unset):
            ownership_scope = UNSET
        else:
            ownership_scope = ScopeEnum(_ownership_scope)

        name = d.pop("Name", UNSET)

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        _scope = d.pop("Scope", UNSET)
        scope: WorkflowProfileScopeEnum | Unset
        if isinstance(_scope, Unset):
            scope = UNSET
        else:
            scope = WorkflowProfileScopeEnum(_scope)

        def _parse_fleet_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fleet_id = _parse_fleet_id(d.pop("FleetId", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        is_default = d.pop("IsDefault", UNSET)

        active = d.pop("Active", UNSET)

        def _parse_source_template(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_template = _parse_source_template(d.pop("SourceTemplate", UNSET))

        language_hints = cast(list[str], d.pop("LanguageHints", UNSET))

        def _parse_lint_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lint_command = _parse_lint_command(d.pop("LintCommand", UNSET))

        def _parse_build_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        build_command = _parse_build_command(d.pop("BuildCommand", UNSET))

        def _parse_unit_test_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        unit_test_command = _parse_unit_test_command(d.pop("UnitTestCommand", UNSET))

        def _parse_abbreviated_unit_test_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        abbreviated_unit_test_command = _parse_abbreviated_unit_test_command(d.pop("AbbreviatedUnitTestCommand", UNSET))

        def _parse_integration_test_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        integration_test_command = _parse_integration_test_command(d.pop("IntegrationTestCommand", UNSET))

        def _parse_e2e_test_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        e2e_test_command = _parse_e2e_test_command(d.pop("E2ETestCommand", UNSET))

        def _parse_migration_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        migration_command = _parse_migration_command(d.pop("MigrationCommand", UNSET))

        def _parse_security_scan_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        security_scan_command = _parse_security_scan_command(d.pop("SecurityScanCommand", UNSET))

        def _parse_performance_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        performance_command = _parse_performance_command(d.pop("PerformanceCommand", UNSET))

        def _parse_package_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        package_command = _parse_package_command(d.pop("PackageCommand", UNSET))

        def _parse_deployment_verification_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        deployment_verification_command = _parse_deployment_verification_command(
            d.pop("DeploymentVerificationCommand", UNSET)
        )

        def _parse_rollback_verification_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rollback_verification_command = _parse_rollback_verification_command(
            d.pop("RollbackVerificationCommand", UNSET)
        )

        def _parse_publish_artifact_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        publish_artifact_command = _parse_publish_artifact_command(d.pop("PublishArtifactCommand", UNSET))

        def _parse_release_versioning_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        release_versioning_command = _parse_release_versioning_command(d.pop("ReleaseVersioningCommand", UNSET))

        def _parse_changelog_generation_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        changelog_generation_command = _parse_changelog_generation_command(d.pop("ChangelogGenerationCommand", UNSET))

        required_secrets = cast(list[str], d.pop("RequiredSecrets", UNSET))

        _required_inputs = d.pop("RequiredInputs", UNSET)
        required_inputs: list[WorkflowInputReferenceInput] | Unset = UNSET
        if _required_inputs is not UNSET:
            required_inputs = []
            for required_inputs_item_data in _required_inputs:
                required_inputs_item = WorkflowInputReferenceInput.from_dict(required_inputs_item_data)

                required_inputs.append(required_inputs_item)

        expected_artifacts = cast(list[str], d.pop("ExpectedArtifacts", UNSET))

        _environments = d.pop("Environments", UNSET)
        environments: list[WorkflowEnvironmentProfileInput] | Unset = UNSET
        if _environments is not UNSET:
            environments = []
            for environments_item_data in _environments:
                environments_item = WorkflowEnvironmentProfileInput.from_dict(environments_item_data)

                environments.append(environments_item)

        _created_utc = d.pop("CreatedUtc", UNSET)
        created_utc: datetime.datetime | Unset
        if isinstance(_created_utc, Unset):
            created_utc = UNSET
        else:
            created_utc = datetime.datetime.fromisoformat(_created_utc)

        _last_update_utc = d.pop("LastUpdateUtc", UNSET)
        last_update_utc: datetime.datetime | Unset
        if isinstance(_last_update_utc, Unset):
            last_update_utc = UNSET
        else:
            last_update_utc = datetime.datetime.fromisoformat(_last_update_utc)

        workflow_profile_input = cls(
            id=id,
            tenant_id=tenant_id,
            user_id=user_id,
            ownership_scope=ownership_scope,
            name=name,
            description=description,
            scope=scope,
            fleet_id=fleet_id,
            vessel_id=vessel_id,
            is_default=is_default,
            active=active,
            source_template=source_template,
            language_hints=language_hints,
            lint_command=lint_command,
            build_command=build_command,
            unit_test_command=unit_test_command,
            abbreviated_unit_test_command=abbreviated_unit_test_command,
            integration_test_command=integration_test_command,
            e2e_test_command=e2e_test_command,
            migration_command=migration_command,
            security_scan_command=security_scan_command,
            performance_command=performance_command,
            package_command=package_command,
            deployment_verification_command=deployment_verification_command,
            rollback_verification_command=rollback_verification_command,
            publish_artifact_command=publish_artifact_command,
            release_versioning_command=release_versioning_command,
            changelog_generation_command=changelog_generation_command,
            required_secrets=required_secrets,
            required_inputs=required_inputs,
            expected_artifacts=expected_artifacts,
            environments=environments,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
        )

        workflow_profile_input.additional_properties = d
        return workflow_profile_input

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
