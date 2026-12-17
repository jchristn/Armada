from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.check_run_status_enum import CheckRunStatusEnum
from ..models.check_run_type_enum import CheckRunTypeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.check_run_artifact_input import CheckRunArtifactInput
    from ..models.check_run_coverage_summary_input import CheckRunCoverageSummaryInput
    from ..models.check_run_test_summary_input import CheckRunTestSummaryInput


T = TypeVar("T", bound="CheckRunImportRequest")

_WIRE_NAMES = camel_names(
    "VesselId",
    "WorkflowProfileId",
    "MissionId",
    "VoyageId",
    "DeploymentId",
    "Type",
    "Status",
    "ProviderName",
    "ExternalId",
    "ExternalUrl",
    "EnvironmentName",
    "Label",
    "BranchName",
    "CommitHash",
    "Command",
    "Summary",
    "Output",
    "ExitCode",
    "TestSummary",
    "CoverageSummary",
    "Artifacts",
    "DurationMs",
    "StartedUtc",
    "CompletedUtc",
)


@_attrs_define
class CheckRunImportRequest:
    """
    Attributes:
        vessel_id (str | Unset):
        workflow_profile_id (None | str | Unset):
        mission_id (None | str | Unset):
        voyage_id (None | str | Unset):
        deployment_id (None | str | Unset):
        type_ (CheckRunTypeEnum | Unset):
        status (CheckRunStatusEnum | Unset):
        provider_name (None | str | Unset):
        external_id (None | str | Unset):
        external_url (None | str | Unset):
        environment_name (None | str | Unset):
        label (None | str | Unset):
        branch_name (None | str | Unset):
        commit_hash (None | str | Unset):
        command (None | str | Unset):
        summary (None | str | Unset):
        output (None | str | Unset):
        exit_code (int | None | Unset):
        test_summary (CheckRunTestSummaryInput | None | Unset):
        coverage_summary (CheckRunCoverageSummaryInput | None | Unset):
        artifacts (list[CheckRunArtifactInput] | Unset):
        duration_ms (int | None | Unset):
        started_utc (datetime.datetime | None | Unset):
        completed_utc (datetime.datetime | None | Unset):
    """

    vessel_id: str | Unset = UNSET
    workflow_profile_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    deployment_id: None | str | Unset = UNSET
    type_: CheckRunTypeEnum | Unset = UNSET
    status: CheckRunStatusEnum | Unset = UNSET
    provider_name: None | str | Unset = UNSET
    external_id: None | str | Unset = UNSET
    external_url: None | str | Unset = UNSET
    environment_name: None | str | Unset = UNSET
    label: None | str | Unset = UNSET
    branch_name: None | str | Unset = UNSET
    commit_hash: None | str | Unset = UNSET
    command: None | str | Unset = UNSET
    summary: None | str | Unset = UNSET
    output: None | str | Unset = UNSET
    exit_code: int | None | Unset = UNSET
    test_summary: CheckRunTestSummaryInput | None | Unset = UNSET
    coverage_summary: CheckRunCoverageSummaryInput | None | Unset = UNSET
    artifacts: list[CheckRunArtifactInput] | Unset = UNSET
    duration_ms: int | None | Unset = UNSET
    started_utc: datetime.datetime | None | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.check_run_coverage_summary_input import CheckRunCoverageSummaryInput  # noqa: PLC0415
        from ..models.check_run_test_summary_input import CheckRunTestSummaryInput  # noqa: PLC0415

        vessel_id = self.vessel_id

        workflow_profile_id: None | str | Unset
        if isinstance(self.workflow_profile_id, Unset):
            workflow_profile_id = UNSET
        else:
            workflow_profile_id = self.workflow_profile_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        deployment_id: None | str | Unset
        if isinstance(self.deployment_id, Unset):
            deployment_id = UNSET
        else:
            deployment_id = self.deployment_id

        type_: str | Unset = UNSET
        if not isinstance(self.type_, Unset):
            type_ = self.type_.value

        status: str | Unset = UNSET
        if not isinstance(self.status, Unset):
            status = self.status.value

        provider_name: None | str | Unset
        if isinstance(self.provider_name, Unset):
            provider_name = UNSET
        else:
            provider_name = self.provider_name

        external_id: None | str | Unset
        if isinstance(self.external_id, Unset):
            external_id = UNSET
        else:
            external_id = self.external_id

        external_url: None | str | Unset
        if isinstance(self.external_url, Unset):
            external_url = UNSET
        else:
            external_url = self.external_url

        environment_name: None | str | Unset
        if isinstance(self.environment_name, Unset):
            environment_name = UNSET
        else:
            environment_name = self.environment_name

        label: None | str | Unset
        if isinstance(self.label, Unset):
            label = UNSET
        else:
            label = self.label

        branch_name: None | str | Unset
        if isinstance(self.branch_name, Unset):
            branch_name = UNSET
        else:
            branch_name = self.branch_name

        commit_hash: None | str | Unset
        if isinstance(self.commit_hash, Unset):
            commit_hash = UNSET
        else:
            commit_hash = self.commit_hash

        command: None | str | Unset
        if isinstance(self.command, Unset):
            command = UNSET
        else:
            command = self.command

        summary: None | str | Unset
        if isinstance(self.summary, Unset):
            summary = UNSET
        else:
            summary = self.summary

        output: None | str | Unset
        if isinstance(self.output, Unset):
            output = UNSET
        else:
            output = self.output

        exit_code: int | None | Unset
        if isinstance(self.exit_code, Unset):
            exit_code = UNSET
        else:
            exit_code = self.exit_code

        test_summary: dict[str, Any] | None | Unset
        if isinstance(self.test_summary, Unset):
            test_summary = UNSET
        elif isinstance(self.test_summary, CheckRunTestSummaryInput):
            test_summary = self.test_summary.to_dict()
        else:
            test_summary = self.test_summary

        coverage_summary: dict[str, Any] | None | Unset
        if isinstance(self.coverage_summary, Unset):
            coverage_summary = UNSET
        elif isinstance(self.coverage_summary, CheckRunCoverageSummaryInput):
            coverage_summary = self.coverage_summary.to_dict()
        else:
            coverage_summary = self.coverage_summary

        artifacts: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.artifacts, Unset):
            artifacts = []
            for artifacts_item_data in self.artifacts:
                artifacts_item = artifacts_item_data.to_dict()
                artifacts.append(artifacts_item)

        duration_ms: int | None | Unset
        if isinstance(self.duration_ms, Unset):
            duration_ms = UNSET
        else:
            duration_ms = self.duration_ms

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
        field_dict.update({})
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if workflow_profile_id is not UNSET:
            field_dict["WorkflowProfileId"] = workflow_profile_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if deployment_id is not UNSET:
            field_dict["DeploymentId"] = deployment_id
        if type_ is not UNSET:
            field_dict["Type"] = type_
        if status is not UNSET:
            field_dict["Status"] = status
        if provider_name is not UNSET:
            field_dict["ProviderName"] = provider_name
        if external_id is not UNSET:
            field_dict["ExternalId"] = external_id
        if external_url is not UNSET:
            field_dict["ExternalUrl"] = external_url
        if environment_name is not UNSET:
            field_dict["EnvironmentName"] = environment_name
        if label is not UNSET:
            field_dict["Label"] = label
        if branch_name is not UNSET:
            field_dict["BranchName"] = branch_name
        if commit_hash is not UNSET:
            field_dict["CommitHash"] = commit_hash
        if command is not UNSET:
            field_dict["Command"] = command
        if summary is not UNSET:
            field_dict["Summary"] = summary
        if output is not UNSET:
            field_dict["Output"] = output
        if exit_code is not UNSET:
            field_dict["ExitCode"] = exit_code
        if test_summary is not UNSET:
            field_dict["TestSummary"] = test_summary
        if coverage_summary is not UNSET:
            field_dict["CoverageSummary"] = coverage_summary
        if artifacts is not UNSET:
            field_dict["Artifacts"] = artifacts
        if duration_ms is not UNSET:
            field_dict["DurationMs"] = duration_ms
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.check_run_artifact_input import CheckRunArtifactInput  # noqa: PLC0415
        from ..models.check_run_coverage_summary_input import CheckRunCoverageSummaryInput  # noqa: PLC0415
        from ..models.check_run_test_summary_input import CheckRunTestSummaryInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId", UNSET)

        def _parse_workflow_profile_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        workflow_profile_id = _parse_workflow_profile_id(d.pop("WorkflowProfileId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_deployment_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        deployment_id = _parse_deployment_id(d.pop("DeploymentId", UNSET))

        _type_ = d.pop("Type", UNSET)
        type_: CheckRunTypeEnum | Unset
        if isinstance(_type_, Unset):
            type_ = UNSET
        else:
            type_ = CheckRunTypeEnum(_type_)

        _status = d.pop("Status", UNSET)
        status: CheckRunStatusEnum | Unset
        if isinstance(_status, Unset):
            status = UNSET
        else:
            status = CheckRunStatusEnum(_status)

        def _parse_provider_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        provider_name = _parse_provider_name(d.pop("ProviderName", UNSET))

        def _parse_external_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        external_id = _parse_external_id(d.pop("ExternalId", UNSET))

        def _parse_external_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        external_url = _parse_external_url(d.pop("ExternalUrl", UNSET))

        def _parse_environment_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        environment_name = _parse_environment_name(d.pop("EnvironmentName", UNSET))

        def _parse_label(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        label = _parse_label(d.pop("Label", UNSET))

        def _parse_branch_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        branch_name = _parse_branch_name(d.pop("BranchName", UNSET))

        def _parse_commit_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        commit_hash = _parse_commit_hash(d.pop("CommitHash", UNSET))

        def _parse_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        command = _parse_command(d.pop("Command", UNSET))

        def _parse_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary = _parse_summary(d.pop("Summary", UNSET))

        def _parse_output(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        output = _parse_output(d.pop("Output", UNSET))

        def _parse_exit_code(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        exit_code = _parse_exit_code(d.pop("ExitCode", UNSET))

        def _parse_test_summary(data: object) -> CheckRunTestSummaryInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                test_summary_type_0 = CheckRunTestSummaryInput.from_dict(data)

                return test_summary_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CheckRunTestSummaryInput | None | Unset, data)

        test_summary = _parse_test_summary(d.pop("TestSummary", UNSET))

        def _parse_coverage_summary(data: object) -> CheckRunCoverageSummaryInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                coverage_summary_type_0 = CheckRunCoverageSummaryInput.from_dict(data)

                return coverage_summary_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CheckRunCoverageSummaryInput | None | Unset, data)

        coverage_summary = _parse_coverage_summary(d.pop("CoverageSummary", UNSET))

        _artifacts = d.pop("Artifacts", UNSET)
        artifacts: list[CheckRunArtifactInput] | Unset = UNSET
        if _artifacts is not UNSET:
            artifacts = []
            for artifacts_item_data in _artifacts:
                artifacts_item = CheckRunArtifactInput.from_dict(artifacts_item_data)

                artifacts.append(artifacts_item)

        def _parse_duration_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        duration_ms = _parse_duration_ms(d.pop("DurationMs", UNSET))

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

        check_run_import_request = cls(
            vessel_id=vessel_id,
            workflow_profile_id=workflow_profile_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            deployment_id=deployment_id,
            type_=type_,
            status=status,
            provider_name=provider_name,
            external_id=external_id,
            external_url=external_url,
            environment_name=environment_name,
            label=label,
            branch_name=branch_name,
            commit_hash=commit_hash,
            command=command,
            summary=summary,
            output=output,
            exit_code=exit_code,
            test_summary=test_summary,
            coverage_summary=coverage_summary,
            artifacts=artifacts,
            duration_ms=duration_ms,
            started_utc=started_utc,
            completed_utc=completed_utc,
        )

        check_run_import_request.additional_properties = d
        return check_run_import_request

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
