using System;
using Sam.Connectors.Models;

namespace Sam.Connectors.Details.Rithmic;

public static class RithmicConnectionFactory
{
	public static RithmicConnectionRoute Rithmic_01_AURORA { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_xo_domain",
		DomainServerAddress = "ritpz04427.04.rithmic.com:65000~ritpz04427.04.rithmic.net:65000~ritpz04427.04.theomne.net:65000~ritpz04427.04.theomne.com:65000",
		LicenseServerAddress = "ritpz04427.04.rithmic.com:56000~ritpz04427.04.rithmic.net:56000~ritpz04427.04.theomne.net:56000~ritpz04427.04.theomne.com:56000",
		LocationBrokerAddress = "ritpz04427.04.rithmic.com:64100",
		LoggerAddress = "ritpz04427.04.rithmic.com:64100",
		LogType = "log_net",
		AdminDomain = "dd_admin_xo_sslc",
		OrdersConnectionPoint = "login_agent_op_xoc",
		MarketConnectionPoint = "login_agent_tp_xoc",
		PnLConnectionPoint = "login_agent_pnl_xoc",
		HistoryConnectionPoint = "login_agent_history_xoc",
		IndicatorConnectionPoint = "login_agent_indicatorc",
		RepositoryConnectionPoint = "login_agent_repository_xoc"
	};

	public static RithmicConnectionRoute Rithmic_01_CHICAGO { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_01_dmz_domain",
		DomainServerAddress = "ritpz01001.01.rithmic.com:65000~ritpz01000.01.rithmic.com:65000~ritpz01001.01.rithmic.net:65000~ritpz01000.01.rithmic.net:65000~ritpz01001.01.theomne.net:65000~ritpz01000.01.theomne.net:65000~ritpz01001.01.theomne.com:65000~ritpz01000.01.theomne.com:65000",
		LicenseServerAddress = "ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz01000.01.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_prodc",
		MarketConnectionPoint = "login_agent_tp_r01c",
		PnLConnectionPoint = "login_agent_pnl_sslc",
		HistoryConnectionPoint = "login_agent_historyc",
		IndicatorConnectionPoint = "login_agent_indicatorc",
		RepositoryConnectionPoint = "login_agent_repositoryc"
	};

	public static RithmicConnectionRoute Rithmic_01_COLO75 { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_colo_75_domain",
		DomainServerAddress = "ritpz04425-eth2.75.04.rithmic.com:65000~ritpz04421-eth5.75.04.rithmic.com:65000",
		LicenseServerAddress = "ritpz04421-eth5.75.04.rithmic.com:56000~ritpz04425-eth2.75.04.rithmic.com:56000",
		LocationBrokerAddress = "ritpz04421-eth5.75.04.rithmic.com:64100",
		LoggerAddress = "ritpz04421-eth5.75.04.rithmic.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_75c",
		OrdersConnectionPoint = "login_agent_op_75c",
		MarketConnectionPoint = "login_agent_tp_75_zsslc",
		PnLConnectionPoint = "login_agent_pnl_75c",
		HistoryConnectionPoint = "login_agent_history_75c",
		IndicatorConnectionPoint = "login_agent_indicatorc",
		RepositoryConnectionPoint = "login_agent_repository_75c"
	};

	public static RithmicConnectionRoute Rithmic_01_EUROPE { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_01_dmz_domain",
		DomainServerAddress = "ritpz01001.01.rithmic.com:65000~ritpz01000.01.rithmic.com:65000~ritpz01001.01.rithmic.net:65000~ritpz01000.01.rithmic.net:65000~ritpz01001.01.theomne.net:65000~ritpz01000.01.theomne.net:65000~ritpz01001.01.theomne.com:65000~ritpz01000.01.theomne.com:65000",
		LicenseServerAddress = "ritpz05001.rithmic.com:56000~ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz05001.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_aws_europec",
		MarketConnectionPoint = "login_agent_tp_aws_europec",
		PnLConnectionPoint = "login_agent_pnl_aws_europec",
		HistoryConnectionPoint = "login_agent_historyc",
		IndicatorConnectionPoint = "login_agent_indicatorc",
		RepositoryConnectionPoint = "login_agent_repositoryc"
	};

	public static RithmicConnectionRoute Rithmic_01_FRANKFURT { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_aws_eu_domain",
		DomainServerAddress = "ritpz01001.01.rithmic.com:65000~ritpz01000.01.rithmic.com:65000~ritpz01001.01.rithmic.net:65000~ritpz01000.01.rithmic.net:65000~ritpz01001.01.theomne.net:65000~ritpz01000.01.theomne.net:65000~ritpz01001.01.theomne.com:65000~ritpz01000.01.theomne.com:65000",
		LicenseServerAddress = "ritpz17001.rithmic.com:56000~ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz17001.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_aws_frankfurtc",
		MarketConnectionPoint = "login_agent_tp_aws_frankfurtc",
		PnLConnectionPoint = "login_agent_pnl_aws_frankfurtc",
		HistoryConnectionPoint = "login_agent_history_aws_frankfurtc",
		IndicatorConnectionPoint = "login_agent_indicatorc",
		RepositoryConnectionPoint = "login_agent_repository_aws_frankfurtc"
	};

	public static RithmicConnectionRoute Rithmic_01_TOKYO { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_aws_jp_domain",
		DomainServerAddress = "ritpz01001.01.rithmic.com:65000~ritpz01000.01.rithmic.com:65000~ritpz01001.01.rithmic.net:65000~ritpz01000.01.rithmic.net:65000~ritpz01001.01.theomne.net:65000~ritpz01000.01.theomne.net:65000~ritpz01001.01.theomne.com:65000~ritpz01000.01.theomne.com:65000",
		LicenseServerAddress = "ritpz15001.rithmic.com:56000~ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz15001.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_aws_tokyoc",
		MarketConnectionPoint = "login_agent_tp_aws_tokyoc",
		PnLConnectionPoint = "login_agent_pnl_aws_tokyoc",
		HistoryConnectionPoint = "login_agent_history_aws_tokyoc",
		IndicatorConnectionPoint = "login_agent_indicatorc",
		RepositoryConnectionPoint = "login_agent_repository_aws_tokyoc"
	};

	public static RithmicConnectionRoute Rithmic_01_HONGKONG { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_aws_hk_domain",
		DomainServerAddress = "ritpz01001.01.rithmic.com:65000~ritpz01000.01.rithmic.com:65000~ritpz01001.01.rithmic.net:65000~ritpz01000.01.rithmic.net:65000~ritpz01001.01.theomne.net:65000~ritpz01000.01.theomne.net:65000~ritpz01001.01.theomne.com:65000~ritpz01000.01.theomne.com:65000",
		LicenseServerAddress = "ritpz19001.rithmic.com:56000~ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz19001.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_aws_hongkongc",
		MarketConnectionPoint = "login_agent_tp_aws_hongkongc",
		PnLConnectionPoint = "login_agent_pnl_aws_hongkongc",
		HistoryConnectionPoint = "login_agent_history_aws_hongkongc",
		IndicatorConnectionPoint = "login_agent_indicatorc",
		RepositoryConnectionPoint = "login_agent_repository_aws_hongkongc"
	};

	public static RithmicConnectionRoute Rithmic_01_MDP3 { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_01_dmz_domain",
		DomainServerAddress = "ritpz01001.01.rithmic.com:65000~ritpz01000.01.rithmic.com:65000~ritpz01001.01.rithmic.net:65000~ritpz01000.01.rithmic.net:65000~ritpz01001.01.theomne.net:65000~ritpz01000.01.theomne.net:65000~ritpz01001.01.theomne.com:65000~ritpz01000.01.theomne.com:65000",
		LicenseServerAddress = "ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz01000.01.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_prodc",
		MarketConnectionPoint = "login_agent_tp01_sumc",
		PnLConnectionPoint = "login_agent_pnl_sslc",
		HistoryConnectionPoint = "login_agent_historyc",
		IndicatorConnectionPoint = "login_agent_indicatorc",
		RepositoryConnectionPoint = "login_agent_repositoryc"
	};

	public static RithmicConnectionRoute Rithmic_01_SAOPAOLO { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_aws_br_domain",
		DomainServerAddress = "ritpz01001.01.rithmic.com:65000~ritpz01000.01.rithmic.com:65000~ritpz01001.01.rithmic.net:65000~ritpz01000.01.rithmic.net:65000~ritpz01001.01.theomne.net:65000~ritpz01000.01.theomne.net:65000~ritpz01001.01.theomne.com:65000~ritpz01000.01.theomne.com:65000",
		LicenseServerAddress = "ritpz18001.rithmic.com:56000~ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz18001.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_aws_saopaoloc",
		MarketConnectionPoint = "login_agent_tp_aws_saopaoloc",
		PnLConnectionPoint = "login_agent_pnl_aws_saopaoloc",
		HistoryConnectionPoint = "login_agent_history_aws_saopaoloc",
		IndicatorConnectionPoint = "login_agent_indicatorc",
		RepositoryConnectionPoint = "login_agent_repository_aws_saopaoloc"
	};

	public static RithmicConnectionRoute Rithmic_01_SINGAPORE { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_aws_sg_domain",
		DomainServerAddress = "ritpz01001.01.rithmic.com:65000~ritpz01000.01.rithmic.com:65000~ritpz01001.01.rithmic.net:65000~ritpz01000.01.rithmic.net:65000~ritpz01001.01.theomne.net:65000~ritpz01000.01.theomne.net:65000~ritpz01001.01.theomne.com:65000~ritpz01000.01.theomne.com:65000",
		LicenseServerAddress = "ritpz06001.rithmic.com:56000~ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz06001.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_aws_singaporec",
		MarketConnectionPoint = "login_agent_tp_aws_singaporec",
		PnLConnectionPoint = "login_agent_pnl_aws_asiac",
		HistoryConnectionPoint = "login_agent_history_aws_singaporec",
		IndicatorConnectionPoint = "login_agent_indicatorc",
		RepositoryConnectionPoint = "login_agent_repository_aws_singaporec"
	};

	public static RithmicConnectionRoute Rithmic_01_SYDNEY { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_aws_au_domain",
		DomainServerAddress = "ritpz01001.01.rithmic.com:65000~ritpz01000.01.rithmic.com:65000~ritpz01001.01.rithmic.net:65000~ritpz01000.01.rithmic.net:65000~ritpz01001.01.theomne.net:65000~ritpz01000.01.theomne.net:65000~ritpz01001.01.theomne.com:65000~ritpz01000.01.theomne.com:65000",
		LicenseServerAddress = "ritpz20001.rithmic.com:56000~ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz20001.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_aws_sydneyc",
		MarketConnectionPoint = "login_agent_tp_aws_sydneyc",
		PnLConnectionPoint = "login_agent_pnl_aws_sydneyc",
		HistoryConnectionPoint = "login_agent_history_aws_sydneyc",
		IndicatorConnectionPoint = "login_agent_indicatorc",
		RepositoryConnectionPoint = "login_agent_repository_aws_sydneyc"
	};

	public static RithmicConnectionRoute Rithmic_01_US_EAST { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_01_dmz_domain",
		DomainServerAddress = "ritpz01001.01.rithmic.com:65000~ritpz01000.01.rithmic.com:65000~ritpz01001.01.rithmic.net:65000~ritpz01000.01.rithmic.net:65000~ritpz01001.01.theomne.net:65000~ritpz01000.01.theomne.net:65000~ritpz01001.01.theomne.com:65000~ritpz01000.01.theomne.com:65000",
		LicenseServerAddress = "ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz01000.01.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_aws_eastc",
		MarketConnectionPoint = "login_agent_tp_aws_eastc",
		PnLConnectionPoint = "login_agent_pnl_aws1c",
		HistoryConnectionPoint = "login_agent_historyc",
		IndicatorConnectionPoint = "login_agent_indicatorc",
		RepositoryConnectionPoint = "login_agent_repositoryc"
	};

	public static RithmicConnectionRoute Rithmic_01_US_WEST { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_01_dmz_domain",
		DomainServerAddress = "ritpz01001.01.rithmic.com:65000~ritpz01000.01.rithmic.com:65000~ritpz01001.01.rithmic.net:65000~ritpz01000.01.rithmic.net:65000~ritpz01001.01.theomne.net:65000~ritpz01000.01.theomne.net:65000~ritpz01001.01.theomne.com:65000~ritpz01000.01.theomne.com:65000",
		LicenseServerAddress = "ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz01000.01.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_aws_westc",
		MarketConnectionPoint = "login_agent_tp_aws_westc",
		PnLConnectionPoint = "login_agent_pnl_aws_wcc",
		HistoryConnectionPoint = "login_agent_historyc",
		IndicatorConnectionPoint = "login_agent_indicatorc",
		RepositoryConnectionPoint = "login_agent_repositoryc"
	};

	public static RithmicConnectionRoute Rithmic_04_COLO_AURORA { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_04_prod_dmz_domain",
		DomainServerAddress = "ritpz04421.04.rithmic.com:65000~ritpz04421.04.rithmic.net:65000~ritpz04421.04.theomne.net:65000~ritpz04421.04.theomne.com:65000",
		LicenseServerAddress = "ritpz04421.04.rithmic.com:56000~ritpz04421.04.rithmic.net:56000~ritpz04421.04.theomne.net:56000~ritpz04421.04.theomne.com:56000",
		LocationBrokerAddress = "ritpz04421.04.rithmic.com:64100",
		LoggerAddress = "ritpz04421.04.rithmic.com:45454~ritpz04421.04.rithmic.net:45454~ritpz04421.04.theomne.net:45454~ritpz04421.04.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_opc",
		MarketConnectionPoint = "login_agent_tpc",
		PnLConnectionPoint = "login_agent_pnlc",
		HistoryConnectionPoint = "login_agent_historyc",
		IndicatorConnectionPoint = "login_agent_indicatorc",
		RepositoryConnectionPoint = "login_agent_repositoryc"
	};

	public static RithmicConnectionRoute Rithmic_04_COLO_AURORA_AREA { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_xo_domain",
		DomainServerAddress = "ritpz04427.04.rithmic.com:65000~ritpz04427.04.rithmic.net:65000~ritpz04427.04.theomne.net:65000~ritpz04427.04.theomne.com:65000",
		LicenseServerAddress = "ritpz04427.04.rithmic.com:56000~ritpz04427.04.rithmic.net:56000~ritpz04427.04.theomne.net:56000~ritpz04427.04.theomne.com:56000",
		LocationBrokerAddress = "ritpz04427.04.rithmic.com:64100",
		LoggerAddress = "ritpz04427.04.rithmic.com:45454~ritpz04427.04.rithmic.net:45454~ritpz04427.04.theomne.net:45454~ritpz04427.04.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_xo_sslc",
		OrdersConnectionPoint = "login_agent_op04_xoc",
		MarketConnectionPoint = "login_agent_tp04_xoc",
		PnLConnectionPoint = "login_agent_pnl04_xoc",
		HistoryConnectionPoint = "login_agent_hp04_xoc",
		IndicatorConnectionPoint = "login_agent_indicatorc",
		RepositoryConnectionPoint = "login_agent_repo04_xoc"
	};

	public static RithmicConnectionRoute Rithmic_04_COLO_COLO_75 { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_colo_75_domain",
		DomainServerAddress = "ritpz04425-eth2.75.04.rithmic.com:65000~ritpz04421-eth5.75.04.rithmic.com:65000",
		LicenseServerAddress = "ritpz04421-eth5.75.04.rithmic.com:56000~ritpz04425-eth2.75.04.rithmic.com:56000",
		LocationBrokerAddress = "ritpz04421-eth5.75.04.rithmic.com:64100",
		LoggerAddress = "ritpz04421-eth5.75.04.rithmic.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_colo_75c",
		OrdersConnectionPoint = "login_agent_op_colo_75c",
		MarketConnectionPoint = "login_agent_tp_colo_75c",
		PnLConnectionPoint = "login_agent_pnl_colo_75c",
		HistoryConnectionPoint = "login_agent_history_colo_75c",
		IndicatorConnectionPoint = "login_agent_indicatorc",
		RepositoryConnectionPoint = "login_agent_repository_colo_75c"
	};

	public static RithmicConnectionRoute Rithmic_MES_CHICAGO { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_01_dmz_domain",
		DomainServerAddress = "ritpz01001.01.rithmic.com:65000~ritpz01000.01.rithmic.com:65000~ritpz01001.01.rithmic.net:65000~ritpz01000.01.rithmic.net:65000~ritpz01001.01.theomne.net:65000~ritpz01000.01.theomne.net:65000~ritpz01001.01.theomne.com:65000~ritpz01000.01.theomne.com:65000",
		LicenseServerAddress = "ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz01000.01.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_mesc",
		MarketConnectionPoint = "login_agent_tp_mesc",
		PnLConnectionPoint = "login_agent_pnl_mesc",
		HistoryConnectionPoint = "login_agent_hp_mesc",
		IndicatorConnectionPoint = "login_agent_indicator_mesc",
		RepositoryConnectionPoint = "login_agent_rp_mesc"
	};

	public static RithmicConnectionRoute Rithmic_MES_SINGAPORE { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_01_dmz_domain",
		DomainServerAddress = "ritpz01001.01.rithmic.com:65000~ritpz01000.01.rithmic.com:65000~ritpz01001.01.rithmic.net:65000~ritpz01000.01.rithmic.net:65000~ritpz01001.01.theomne.net:65000~ritpz01000.01.theomne.net:65000~ritpz01001.01.theomne.com:65000~ritpz01000.01.theomne.com:65000",
		LicenseServerAddress = "ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz01000.01.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_mes_singaporec",
		MarketConnectionPoint = "login_agent_tp_mes_singaporec",
		PnLConnectionPoint = "login_agent_pnl_mes_singaporec",
		HistoryConnectionPoint = "login_agent_hp_mesc",
		IndicatorConnectionPoint = "login_agent_indicator_mesc",
		RepositoryConnectionPoint = "login_agent_rp_mesc"
	};

	public static RithmicConnectionRoute Rithmic_MES_TOKYO { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_01_dmz_domain",
		DomainServerAddress = "ritpz01001.01.rithmic.com:65000~ritpz01000.01.rithmic.com:65000~ritpz01001.01.rithmic.net:65000~ritpz01000.01.rithmic.net:65000~ritpz01001.01.theomne.net:65000~ritpz01000.01.theomne.net:65000~ritpz01001.01.theomne.com:65000~ritpz01000.01.theomne.com:65000",
		LicenseServerAddress = "ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz01000.01.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_mes_tokyoc",
		MarketConnectionPoint = "login_agent_tp_mes_tokyoc",
		PnLConnectionPoint = "login_agent_pnl_mes_tokyoc",
		HistoryConnectionPoint = "login_agent_hp_mesc",
		IndicatorConnectionPoint = "login_agent_indicator_mesc",
		RepositoryConnectionPoint = "login_agent_rp_mesc"
	};

	public static RithmicConnectionRoute Rithmic_PAPER_CHICAGO { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_paper_prod_domain",
		DomainServerAddress = "ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz01004.01.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz01004.01.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01004.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz04063.04.rithmic.com:64100",
		LoggerAddress = "ritpz04063.04.rithmic.com:45454~ritpz01004.01.rithmic.com:45454~ritpz04063.04.rithmic.net:45454~ritpz01004.01.rithmic.net:45454~ritpz04063.04.theomne.net:45454~ritpz01004.01.theomne.net:45454~ritpz04063.04.theomne.com:45454~ritpz01004.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_paperc",
		MarketConnectionPoint = "login_agent_tp_agg_paperc",
		PnLConnectionPoint = "login_agent_pnl_paperc",
		HistoryConnectionPoint = "login_agent_history_paperc",
		IndicatorConnectionPoint = "login_agent_indicator_paperc",
		RepositoryConnectionPoint = "login_agent_repositoryc"
	};

	public static RithmicConnectionRoute Rithmic_PAPER_COLO75 { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_colo_75_domain",
		DomainServerAddress = "ritpz04425-eth2.75.04.rithmic.com:65000~ritpz04421-eth5.75.04.rithmic.com:65000",
		LicenseServerAddress = "ritpz04421-eth5.75.04.rithmic.com:56000~ritpz04425-eth2.75.04.rithmic.com:56000",
		LocationBrokerAddress = "ritpz04421-eth5.75.04.rithmic.com:64100",
		LoggerAddress = "ritpz04421-eth5.75.04.rithmic.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_paperc",
		MarketConnectionPoint = "login_agent_tp_paperc",
		PnLConnectionPoint = "login_agent_pnl_paperc",
		HistoryConnectionPoint = "login_agent_history_paperc",
		IndicatorConnectionPoint = "login_agent_indicator_paperc",
		RepositoryConnectionPoint = "login_agent_repository_paperc"
	};

	public static RithmicConnectionRoute Rithmic_PAPER_EUROPE { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_paper_aws_irl_domain",
		DomainServerAddress = "ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz05001.rithmic.com:56000~ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz01004.01.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz01004.01.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01004.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz05001.rithmic.com:63100",
		LoggerAddress = "ritpz04063.04.rithmic.com:45454~ritpz01004.01.rithmic.com:45454~ritpz04063.04.rithmic.net:45454~ritpz01004.01.rithmic.net:45454~ritpz04063.04.theomne.net:45454~ritpz01004.01.theomne.net:45454~ritpz04063.04.theomne.com:45454~ritpz01004.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_aws_europec",
		MarketConnectionPoint = "login_agent_tp_agg_aws_europec",
		PnLConnectionPoint = "login_agent_pnl_paperc",
		HistoryConnectionPoint = "login_agent_history_paperc",
		IndicatorConnectionPoint = "login_agent_indicator_paperc",
		RepositoryConnectionPoint = "login_agent_repository_aws_europec"
	};

	public static RithmicConnectionRoute Rithmic_PAPER_FRANKFURT { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_paper_aws_eu_domain",
		DomainServerAddress = "ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz17001.rithmic.com:56000~ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz01004.01.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz01004.01.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01004.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz17001.rithmic.com:63100",
		LoggerAddress = "ritpz04063.04.rithmic.com:45454~ritpz01004.01.rithmic.com:45454~ritpz04063.04.rithmic.net:45454~ritpz01004.01.rithmic.net:45454~ritpz04063.04.theomne.net:45454~ritpz01004.01.theomne.net:45454~ritpz04063.04.theomne.com:45454~ritpz01004.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_aws_frankfurtc",
		MarketConnectionPoint = "login_agent_tp_agg_aws_frankfurtc",
		PnLConnectionPoint = "login_agent_pnl_aws_frankfurtc",
		HistoryConnectionPoint = "login_agent_history_paper_aws_frankfurtc",
		IndicatorConnectionPoint = "login_agent_indicator_paperc",
		RepositoryConnectionPoint = "login_agent_repository_aws_frankfurtc"
	};

	public static RithmicConnectionRoute Rithmic_PAPER_HONGKONG { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_paper_aws_hk_domain",
		DomainServerAddress = "ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz19001.rithmic.com:56000~ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz01004.01.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz01004.01.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01004.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz19001.rithmic.com:63100",
		LoggerAddress = "ritpz04063.04.rithmic.com:45454~ritpz01004.01.rithmic.com:45454~ritpz04063.04.rithmic.net:45454~ritpz01004.01.rithmic.net:45454~ritpz04063.04.theomne.net:45454~ritpz01004.01.theomne.net:45454~ritpz04063.04.theomne.com:45454~ritpz01004.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_paper_hongkongc",
		MarketConnectionPoint = "login_agent_tp_agg_paper_hongkongc",
		PnLConnectionPoint = "login_agent_pnl_paper_hongkongc",
		HistoryConnectionPoint = "login_agent_history_paper_aws_hongkongc",
		IndicatorConnectionPoint = "login_agent_indicator_paperc",
		RepositoryConnectionPoint = "login_agent_repository_aws_hongkongc"
	};

	public static RithmicConnectionRoute Rithmic_PAPER_SAO_PAOLO { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_paper_aws_br_domain",
		DomainServerAddress = "ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz18001.rithmic.com:56000~ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz01004.01.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz01004.01.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01004.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz18001.rithmic.com:63100",
		LoggerAddress = "ritpz04063.04.rithmic.com:45454~ritpz01004.01.rithmic.com:45454~ritpz04063.04.rithmic.net:45454~ritpz01004.01.rithmic.net:45454~ritpz04063.04.theomne.net:45454~ritpz01004.01.theomne.net:45454~ritpz04063.04.theomne.com:45454~ritpz01004.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_aws_saopaoloc",
		MarketConnectionPoint = "login_agent_tp_agg_aws_saopaoloc",
		PnLConnectionPoint = "login_agent_pnl_aws_saopaoloc",
		HistoryConnectionPoint = "login_agent_history_paper_aws_saopaoloc",
		IndicatorConnectionPoint = "login_agent_indicatorc",
		RepositoryConnectionPoint = "login_agent_repository_aws_saopaoloc"
	};

	public static RithmicConnectionRoute Rithmic_PAPER_SATELITE_LINK { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_paper_prod_satellite_domain",
		DomainServerAddress = "ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz01004.01.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz01004.01.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01004.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz04063.04.rithmic.com:40139",
		LoggerAddress = "ritpz04063.04.rithmic.com:45454~ritpz01004.01.rithmic.com:45454~ritpz04063.04.rithmic.net:45454~ritpz01004.01.rithmic.net:45454~ritpz04063.04.theomne.net:45454~ritpz01004.01.theomne.net:45454~ritpz04063.04.theomne.com:45454~ritpz01004.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_stlt_sslc",
		OrdersConnectionPoint = "login_agent_op_paper_stltc",
		MarketConnectionPoint = "login_agent_tp_paper_stltc",
		PnLConnectionPoint = "login_agent_pnl_paper_stltc",
		HistoryConnectionPoint = "login_agent_hp_paper_stltc",
		IndicatorConnectionPoint = "login_agent_indicatorc",
		RepositoryConnectionPoint = "login_agent_rp_paper_stltc"
	};

	public static RithmicConnectionRoute Rithmic_PAPER_SINGAPORE { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_paper_aws_sg_domain",
		DomainServerAddress = "ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz06001.rithmic.com:56000~ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz01004.01.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz01004.01.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01004.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz06001.rithmic.com:63100",
		LoggerAddress = "ritpz04063.04.rithmic.com:45454~ritpz01004.01.rithmic.com:45454~ritpz04063.04.rithmic.net:45454~ritpz01004.01.rithmic.net:45454~ritpz04063.04.theomne.net:45454~ritpz01004.01.theomne.net:45454~ritpz04063.04.theomne.com:45454~ritpz01004.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_paper_singaporec",
		MarketConnectionPoint = "login_agent_tp_agg_paper_singaporec",
		PnLConnectionPoint = "login_agent_pnl_paper_singaporec",
		HistoryConnectionPoint = "login_agent_history_paper_aws_singaporec",
		IndicatorConnectionPoint = "login_agent_indicator_paperc",
		RepositoryConnectionPoint = "login_agent_repository_aws_singaporec"
	};

	public static RithmicConnectionRoute Rithmic_PAPER_SYDNEY { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_paper_aws_au_domain",
		DomainServerAddress = "ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz20001.rithmic.com:56000~ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz01004.01.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz01004.01.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01004.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz20001.rithmic.com:63100",
		LoggerAddress = "ritpz04063.04.rithmic.com:45454~ritpz01004.01.rithmic.com:45454~ritpz04063.04.rithmic.net:45454~ritpz01004.01.rithmic.net:45454~ritpz04063.04.theomne.net:45454~ritpz01004.01.theomne.net:45454~ritpz04063.04.theomne.com:45454~ritpz01004.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_paper_sydneyc",
		MarketConnectionPoint = "login_agent_tp_agg_paper_sydneyc",
		PnLConnectionPoint = "login_agent_pnl_paper_sydneyc",
		HistoryConnectionPoint = "login_agent_history_paper_aws_sydneyc",
		IndicatorConnectionPoint = "login_agent_indicator_paperc",
		RepositoryConnectionPoint = "login_agent_repository_aws_sydneyc"
	};

	public static RithmicConnectionRoute Rithmic_PAPER_TOKYO1 { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_paper_aws_jp_domain",
		DomainServerAddress = "ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz15001.rithmic.com:56000~ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz01004.01.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz01004.01.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01004.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz15001.rithmic.com:63100",
		LoggerAddress = "ritpz04063.04.rithmic.com:45454~ritpz01004.01.rithmic.com:45454~ritpz04063.04.rithmic.net:45454~ritpz01004.01.rithmic.net:45454~ritpz04063.04.theomne.net:45454~ritpz01004.01.theomne.net:45454~ritpz04063.04.theomne.com:45454~ritpz01004.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_paper_tokyoc",
		MarketConnectionPoint = "login_agent_tp_agg_paper_tokyoc",
		PnLConnectionPoint = "login_agent_pnl_paper_tokyoc",
		HistoryConnectionPoint = "login_agent_history_paper_aws_tokyoc",
		IndicatorConnectionPoint = "login_agent_indicator_paperc",
		RepositoryConnectionPoint = "login_agent_repository_aws_tokyoc"
	};

	public static RithmicConnectionRoute Rithmic_PAPER_TOKYO2 { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_paper_aws_jp_domain",
		DomainServerAddress = "ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz15001.rithmic.com:56000~ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz01004.01.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz01004.01.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01004.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz15001.rithmic.com:63100",
		LoggerAddress = "ritpz04063.04.rithmic.com:45454~ritpz01004.01.rithmic.com:45454~ritpz04063.04.rithmic.net:45454~ritpz01004.01.rithmic.net:45454~ritpz04063.04.theomne.net:45454~ritpz01004.01.theomne.net:45454~ritpz04063.04.theomne.com:45454~ritpz01004.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_paper_tokyoc",
		MarketConnectionPoint = "login_agent_tp_agg_paper_tokyoc",
		PnLConnectionPoint = "login_agent_pnl_paper_tokyoc",
		HistoryConnectionPoint = "login_agent_history_paper_aws_tokyoc",
		IndicatorConnectionPoint = "login_agent_indicator_paperc",
		RepositoryConnectionPoint = "login_agent_repository_aws_tokyoc"
	};

	public static RithmicConnectionRoute Rithmic_T3_AURORA { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_04_prod_dmz_domain",
		DomainServerAddress = "ritpz04421.04.rithmic.com:65000~ritpz04421.04.rithmic.net:65000~ritpz04421.04.theomne.net:65000~ritpz04421.04.theomne.com:65000",
		LicenseServerAddress = "ritpz04421.04.rithmic.com:56000~ritpz04421.04.rithmic.net:56000~ritpz04421.04.theomne.net:56000~ritpz04421.04.theomne.com:56000",
		LocationBrokerAddress = "ritpz04421.04.rithmic.com:64100",
		LoggerAddress = "ritpz04421.04.rithmic.com:45454~ritpz04421.04.rithmic.net:45454~ritpz04421.04.theomne.net:45454~ritpz04421.04.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_t3c",
		MarketConnectionPoint = "login_agent_tp_t3c",
		PnLConnectionPoint = "login_agent_pnl_t3c",
		HistoryConnectionPoint = "login_agent_history_t3c",
		IndicatorConnectionPoint = "login_agent_indicator_t3c",
		RepositoryConnectionPoint = "login_agent_repository_t3c"
	};

	public static RithmicConnectionRoute Rithmic_T3_SECAUCUS { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_12_prod_dmz_domain",
		DomainServerAddress = "10.64.120.20:65000",
		LicenseServerAddress = "10.64.120.20:56000~ritpz04421.04.rithmic.net:56000~ritpz04421.04.theomne.net:56000~ritpz04421.04.theomne.com:56000",
		LocationBrokerAddress = "10.64.120.20:64100",
		LoggerAddress = "10.64.120.20:45454~ritpz04421.04.rithmic.net:45454~ritpz04421.04.theomne.net:45454~ritpz04421.04.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_lan_sslc",
		OrdersConnectionPoint = "login_agent_op_lan_t3c",
		MarketConnectionPoint = "login_agent_tp_lan_t3c",
		PnLConnectionPoint = "login_agent_pnl_lan_t3c",
		HistoryConnectionPoint = "login_agent_history_lan_t3c",
		IndicatorConnectionPoint = "login_agent_indicator_lan_t3c",
		RepositoryConnectionPoint = "login_agent_repository_lan_t3c"
	};

	public static RithmicConnectionRoute Rithmic_TOPSTEP_TOKYO { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_paper_prod_domain",
		DomainServerAddress = "ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz01004.01.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz01004.01.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01004.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz04063.04.rithmic.com:64100",
		LoggerAddress = "ritpz04063.04.rithmic.com:45454~ritpz01004.01.rithmic.com:45454~ritpz04063.04.rithmic.net:45454~ritpz01004.01.rithmic.net:45454~ritpz04063.04.theomne.net:45454~ritpz01004.01.theomne.net:45454~ritpz04063.04.theomne.com:45454~ritpz01004.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_tst_tokyoc",
		MarketConnectionPoint = "login_agent_tp_tst_tokyoc",
		PnLConnectionPoint = "login_agent_pnl_tst_tokyoc",
		HistoryConnectionPoint = "login_agent_hp_tstc",
		IndicatorConnectionPoint = "login_agent_indicator_tstc",
		RepositoryConnectionPoint = "login_agent_rp_tstc"
	};

	public static RithmicConnectionRoute Rithmic_TOPSTEP_SYDNEY { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_paper_aws_au_domain",
		DomainServerAddress = "ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz20001.rithmic.com:56000~ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz01004.01.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz01004.01.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01004.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz20001.rithmic.com:63100",
		LoggerAddress = "ritpz04063.04.rithmic.com:45454~ritpz01004.01.rithmic.com:45454~ritpz04063.04.rithmic.net:45454~ritpz01004.01.rithmic.net:45454~ritpz04063.04.theomne.net:45454~ritpz01004.01.theomne.net:45454~ritpz04063.04.theomne.com:45454~ritpz01004.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_tst_sydneyc",
		MarketConnectionPoint = "login_agent_tp_tst_sydneyc",
		PnLConnectionPoint = "login_agent_pnl_tst_sydneyc",
		HistoryConnectionPoint = "login_agent_history_topstep_aws_sydneyc",
		IndicatorConnectionPoint = "login_agent_indicator_tstc",
		RepositoryConnectionPoint = "login_agent_tp_agg_tst_sydneyc"
	};

	public static RithmicConnectionRoute Rithmic_TOPSTEP_SINGAPORE { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_paper_prod_domain",
		DomainServerAddress = "ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz01004.01.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz01004.01.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01004.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz04063.04.rithmic.com:64100",
		LoggerAddress = "ritpz04063.04.rithmic.com:45454~ritpz01004.01.rithmic.com:45454~ritpz04063.04.rithmic.net:45454~ritpz01004.01.rithmic.net:45454~ritpz04063.04.theomne.net:45454~ritpz01004.01.theomne.net:45454~ritpz04063.04.theomne.com:45454~ritpz01004.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_tst_singaporec",
		MarketConnectionPoint = "login_agent_tp_tst_singaporec",
		PnLConnectionPoint = "login_agent_pnl_tst_singaporec",
		HistoryConnectionPoint = "login_agent_hp_tstc",
		IndicatorConnectionPoint = "login_agent_indicator_tstc",
		RepositoryConnectionPoint = "login_agent_rp_tstc"
	};

	public static RithmicConnectionRoute Rithmic_TOPSTEP_CHICAGO { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_paper_prod_domain",
		DomainServerAddress = "ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz01004.01.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz01004.01.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01004.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz04063.04.rithmic.com:64100",
		LoggerAddress = "ritpz04063.04.rithmic.com:45454~ritpz01004.01.rithmic.com:45454~ritpz04063.04.rithmic.net:45454~ritpz01004.01.rithmic.net:45454~ritpz04063.04.theomne.net:45454~ritpz01004.01.theomne.net:45454~ritpz04063.04.theomne.com:45454~ritpz01004.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_tstc",
		MarketConnectionPoint = "login_agent_tp_tstc",
		PnLConnectionPoint = "login_agent_pnl_tstc",
		HistoryConnectionPoint = "login_agent_hp_tstc",
		IndicatorConnectionPoint = "login_agent_indicator_tstc",
		RepositoryConnectionPoint = "login_agent_rp_tstc"
	};

	public static RithmicConnectionRoute Rithmic_TOPSTEP_EUROPE { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_paper_prod_domain",
		DomainServerAddress = "ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz05001.rithmic.com:56000~ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz01004.01.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz01004.01.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01004.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz05001.rithmic.com:64100",
		LoggerAddress = "ritpz04063.04.rithmic.com:45454~ritpz01004.01.rithmic.com:45454~ritpz04063.04.rithmic.net:45454~ritpz01004.01.rithmic.net:45454~ritpz04063.04.theomne.net:45454~ritpz01004.01.theomne.net:45454~ritpz04063.04.theomne.com:45454~ritpz01004.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_tst_europec",
		MarketConnectionPoint = "login_agent_tp_tst_europec",
		PnLConnectionPoint = "login_agent_pnl_tst_europec",
		HistoryConnectionPoint = "login_agent_hp_tstc",
		IndicatorConnectionPoint = "login_agent_indicator_tstc",
		RepositoryConnectionPoint = "login_agent_rp_tstc"
	};

	public static RithmicConnectionRoute Rithmic_TOPSTEP_FRANKFURT { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_paper_aws_eu_domain",
		DomainServerAddress = "ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz17001.rithmic.com:56000~ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz01004.01.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz01004.01.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01004.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz17001.rithmic.com:63100",
		LoggerAddress = "ritpz04063.04.rithmic.com:45454~ritpz01004.01.rithmic.com:45454~ritpz04063.04.rithmic.net:45454~ritpz01004.01.rithmic.net:45454~ritpz04063.04.theomne.net:45454~ritpz01004.01.theomne.net:45454~ritpz04063.04.theomne.com:45454~ritpz01004.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_tst_frankfurtc",
		MarketConnectionPoint = "login_agent_tp_tst_frankfurtc",
		PnLConnectionPoint = "login_agent_pnl_tst_frankfurtc",
		HistoryConnectionPoint = "login_agent_history_topstep_aws_frankfurtc",
		IndicatorConnectionPoint = "login_agent_indicator_tstc",
		RepositoryConnectionPoint = "login_agent_repository_tst_frankfurtc"
	};

	public static RithmicConnectionRoute Rithmic_TOPSTEP_HONG_KONG { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_paper_aws_hk_domain",
		DomainServerAddress = "ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz19001.rithmic.com:56000~ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz01004.01.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz01004.01.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01004.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz19001.rithmic.com:63100",
		LoggerAddress = "ritpz04063.04.rithmic.com:45454~ritpz01004.01.rithmic.com:45454~ritpz04063.04.rithmic.net:45454~ritpz01004.01.rithmic.net:45454~ritpz04063.04.theomne.net:45454~ritpz01004.01.theomne.net:45454~ritpz04063.04.theomne.com:45454~ritpz01004.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_tst_hongkongc",
		MarketConnectionPoint = "login_agent_tp_tst_hongkongc",
		PnLConnectionPoint = "login_agent_pnl_tst_hongkongc",
		HistoryConnectionPoint = "login_agent_history_topstep_aws_hongkongc",
		IndicatorConnectionPoint = "login_agent_indicator_tstc",
		RepositoryConnectionPoint = "login_agent_tp_agg_tst_hongkongc"
	};

	public static RithmicConnectionRoute Rithmic_TOPSTEP_SAO_PAOLO { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_paper_aws_br_domain",
		DomainServerAddress = "ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz18001.rithmic.com:56000~ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz01004.01.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz01004.01.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01004.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz18001.rithmic.com:63100",
		LoggerAddress = "ritpz04063.04.rithmic.com:45454~ritpz01004.01.rithmic.com:45454~ritpz04063.04.rithmic.net:45454~ritpz01004.01.rithmic.net:45454~ritpz04063.04.theomne.net:45454~ritpz01004.01.theomne.net:45454~ritpz04063.04.theomne.com:45454~ritpz01004.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_tst_saopaoloc",
		MarketConnectionPoint = "login_agent_tp_tst_saopaoloc",
		PnLConnectionPoint = "login_agent_pnl_tst_hongkongc",
		HistoryConnectionPoint = "login_agent_history_topstep_aws_saopaoloc",
		IndicatorConnectionPoint = "login_agent_indicatorc",
		RepositoryConnectionPoint = "login_agent_repository_tst_saopaoloc"
	};

	public static RithmicConnectionRoute Rithmic_TEST_ORANGEBURG { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_uat_dmz_domain",
		DomainServerAddress = "rituz00100.00.rithmic.com:65000~rituz00100.00.rithmic.net:65000~rituz00100.00.theomne.net:65000~rituz00100.00.theomne.com:65000",
		LicenseServerAddress = "rituz00100.00.rithmic.com:56000~rituz00100.00.rithmic.net:56000~rituz00100.00.theomne.net:56000~rituz00100.00.theomne.com:56000",
		LocationBrokerAddress = "rituz00100.00.rithmic.com:64100",
		LoggerAddress = "rituz00100.00.rithmic.com:45454~rituz00100.00.rithmic.net:45454~rituz00100.00.theomne.net:45454~rituz00100.00.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_opc",
		MarketConnectionPoint = "login_agent_tpc",
		PnLConnectionPoint = "login_agent_pnlc",
		HistoryConnectionPoint = "login_agent_historyc",
		IndicatorConnectionPoint = "login_agent_indicatorc",
		RepositoryConnectionPoint = "login_agent_repositoryc"
	};

	public static RithmicConnectionRoute Rithmic_SPEEDUP_CHICAGO { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_01_dmz_domain",
		DomainServerAddress = "ritpz01001.01.rithmic.com:65000~ritpz01000.01.rithmic.com:65000~ritpz01001.01.rithmic.net:65000~ritpz01000.01.rithmic.net:65000~ritpz01001.01.theomne.net:65000~ritpz01000.01.theomne.net:65000~ritpz01001.01.theomne.com:65000~ritpz01000.01.theomne.com:65000",
		LicenseServerAddress = "ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000",
		LocationBrokerAddress = "ritpz01000.01.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_speedupc",
		MarketConnectionPoint = "login_agent_tp_speedupc",
		PnLConnectionPoint = "login_agent_pnl_speedupc",
		HistoryConnectionPoint = "login_agent_hp_speedupc",
		IndicatorConnectionPoint = "login_agent_indicator_speedupc",
		RepositoryConnectionPoint = "login_agent_rp_speedupc"
	};

	public static RithmicConnectionRoute Rithmic_TRADEIFY_CHICAGO { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_01_dmz_domain",
		DomainServerAddress = "ritpz01001.01.rithmic.com:65000~ritpz01000.01.rithmic.com:65000~ritpz01001.01.rithmic.net:65000~ritpz01000.01.rithmic.net:65000~ritpz01001.01.theomne.net:65000~ritpz01000.01.theomne.net:65000~ritpz01001.01.theomne.com:65000~ritpz01000.01.theomne.com:65000",
		LicenseServerAddress = "ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000~ritpz24050.rithmic.com:56000~ritpz24050.rithmic.net:56000~ritpz24050.theomne.net:56000~ritpz24050.theomne.com:56000~ritpz23010.rithmic.com:56000~ritpz23010.rithmic.net:56000~ritpz23010.theomne.net:56000~ritpz23010.theomne.com:56000~ritpz23011.rithmic.com:56000~ritpz23011.rithmic.net:56000~ritpz23011.theomne.net:56000~ritpz23011.theomne.com:56000~ritpz24013.rithmic.com:56000~ritpz24013.rithmic.net:56000~ritpz24013.theomne.net:56000~ritpz24013.theomne.net:56000",
		LocationBrokerAddress = "ritpz01000.01.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_tfyc",
		MarketConnectionPoint = "login_agent_tp_tfyc",
		PnLConnectionPoint = "login_agent_pnl_tfyc",
		HistoryConnectionPoint = "login_agent_hp_tfyc",
		IndicatorConnectionPoint = "login_agent_indicator_tfyc",
		RepositoryConnectionPoint = "login_agent_rp_tfyc"
	};

	public static RithmicConnectionRoute Rithmic_TRADEIFY_COLO75 { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_colo_75_domain",
		DomainServerAddress = "ritpz04425-eth2.75.04.rithmic.com:65000~ritpz04421-eth5.75.04.rithmic.com:65000",
		LicenseServerAddress = "ritpz04421-eth5.75.04.rithmic.com:56000~ritpz04425-eth2.75.04.rithmic.com:56000",
		LocationBrokerAddress = "ritpz04421-eth5.75.04.rithmic.com:64100",
		LoggerAddress = "ritpz04421-eth5.75.04.rithmic.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_tfyc",
		MarketConnectionPoint = "login_agent_tp_tfyc",
		PnLConnectionPoint = "login_agent_pnl_tfyc",
		HistoryConnectionPoint = "login_agent_history_tfyc",
		IndicatorConnectionPoint = "login_agent_indicator_tfyc",
		RepositoryConnectionPoint = "login_agent_repository_tfyc"
	};

	public static RithmicConnectionRoute Rithmic_TRADEIFY_EUROPE { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_aws_irl_domain",
		DomainServerAddress = "ritpz05004.rithmic.com:65000~ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz05001.rithmic.com:56000~ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000~ritpz24050.rithmic.com:56000~ritpz24050.rithmic.net:56000~ritpz24050.theomne.net:56000~ritpz24050.theomne.com:56000~ritpz23010.rithmic.com:56000~ritpz23010.rithmic.net:56000~ritpz23010.theomne.net:56000~ritpz23010.theomne.com:56000~ritpz23011.rithmic.com:56000~ritpz23011.rithmic.net:56000~ritpz23011.theomne.net:56000~ritpz23011.theomne.com:56000~ritpz24013.rithmic.com:56000~ritpz24013.rithmic.net:56000~ritpz24013.theomne.net:56000~ritpz24013.theomne.com:56000",
		LocationBrokerAddress = "ritpz05001.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_tfy_europec",
		MarketConnectionPoint = "login_agent_tp_tfy_europec",
		PnLConnectionPoint = "login_agent_pnl_tfy_europec",
		HistoryConnectionPoint = "login_agent_history_tfy_europec",
		IndicatorConnectionPoint = "login_agent_indicator_aws_europec",
		RepositoryConnectionPoint = "login_agent_repository_tfy_europec"
	};

	public static RithmicConnectionRoute Rithmic_TRADEIFY_FRANKFURT { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_aws_eu_domain",
		DomainServerAddress = "ritpz23011.rithmic.com:65000~ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz23010.rithmic.com:56000~ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000~ritpz24050.rithmic.com:56000~ritpz24050.rithmic.net:56000~ritpz24050.theomne.net:56000~ritpz24050.theomne.com:56000~ritpz23010.rithmic.com:56000~ritpz23010.rithmic.net:56000~ritpz23010.theomne.net:56000~ritpz23010.theomne.com:56000~ritpz23011.rithmic.com:56000~ritpz23011.rithmic.net:56000~ritpz23011.theomne.net:56000~ritpz23011.theomne.com:56000~ritpz24013.rithmic.com:56000~ritpz24013.rithmic.net:56000~ritpz24013.theomne.net:56000~ritpz24013.theomne.com:56000",
		LocationBrokerAddress = "ritpz23010.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_tfy_frankfurtc",
		MarketConnectionPoint = "login_agent_tp_tfy_frankfurtc",
		PnLConnectionPoint = "login_agent_pnl_tfy_frankfurtc",
		HistoryConnectionPoint = "login_agent_history_tfy_frankfurtc",
		IndicatorConnectionPoint = "login_agent_indicator_aws_tfyc",
		RepositoryConnectionPoint = "login_agent_repository_tfy_frankfurtc"
	};

	public static RithmicConnectionRoute Rithmic_TRADEIFY_HONG_KONG { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_aws_hk_domain",
		DomainServerAddress = "ritpz01001.01.rithmic.com:65000~ritpz01000.01.rithmic.com:65000~ritpz01001.01.rithmic.net:65000~ritpz01000.01.rithmic.net:65000~ritpz01001.01.theomne.net:65000~ritpz01000.01.theomne.net:65000~ritpz01001.01.theomne.com:65000~ritpz01000.01.theomne.com:65000",
		LicenseServerAddress = "ritpz19001.rithmic.com:56000~ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000~ritpz24050.rithmic.com:56000~ritpz24050.rithmic.net:56000~ritpz24050.theomne.net:56000~ritpz24050.theomne.com:56000~ritpz23010.rithmic.com:56000~ritpz23010.rithmic.net:56000~ritpz23010.theomne.net:56000~ritpz23010.theomne.com:56000~ritpz23011.rithmic.com:56000~ritpz23011.rithmic.net:56000~ritpz23011.theomne.net:56000~ritpz23011.theomne.com:56000~ritpz24013.rithmic.com:56000~ritpz24013.rithmic.net:56000~ritpz24013.theomne.net:56000~ritpz24013.theomne.net:56000",
		LocationBrokerAddress = "ritpz19001.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_tfy_hongkongc",
		MarketConnectionPoint = "login_agent_tp_tfy_hongkongc",
		PnLConnectionPoint = "login_agent_pnl_tfy_hongkongc",
		HistoryConnectionPoint = "login_agent_history_tfy_hongkongc",
		IndicatorConnectionPoint = "login_agent_indicator_aws_hongkongc",
		RepositoryConnectionPoint = "login_agent_repository_tfy_hongkongc"
	};

	public static RithmicConnectionRoute Rithmic_TRADEIFY_SAO_PAOLO { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_aws_br_domain",
		DomainServerAddress = "ritpz01001.01.rithmic.com:65000~ritpz01000.01.rithmic.com:65000~ritpz01001.01.rithmic.net:65000~ritpz01000.01.rithmic.net:65000~ritpz01001.01.theomne.net:65000~ritpz01000.01.theomne.net:65000~ritpz01001.01.theomne.com:65000~ritpz01000.01.theomne.com:65000",
		LicenseServerAddress = "ritpz18001.rithmic.com:56000~ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000~ritpz24050.rithmic.com:56000~ritpz24050.rithmic.net:56000~ritpz24050.theomne.net:56000~ritpz24050.theomne.com:56000~ritpz23010.rithmic.com:56000~ritpz23010.rithmic.net:56000~ritpz23010.theomne.net:56000~ritpz23010.theomne.com:56000~ritpz23011.rithmic.com:56000~ritpz23011.rithmic.net:56000~ritpz23011.theomne.net:56000~ritpz23011.theomne.com:56000~ritpz24013.rithmic.com:56000~ritpz24013.rithmic.net:56000~ritpz24013.theomne.net:56000~ritpz24013.theomne.net:56000",
		LocationBrokerAddress = "ritpz18001.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_tfy_saopaoloc",
		MarketConnectionPoint = "login_agent_tp_tfy_saopaoloc",
		PnLConnectionPoint = "login_agent_pnl_tfy_saopaoloc",
		HistoryConnectionPoint = "login_agent_history_tfy_saopaoloc",
		IndicatorConnectionPoint = "login_agent_indicator_aws_saopaoloc",
		RepositoryConnectionPoint = "login_agent_repository_tfy_saopaoloc"
	};

	public static RithmicConnectionRoute Rithmic_TRADEIFY_SINGAPORE { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_aws_sg_domain",
		DomainServerAddress = "ritpz01000.01.rithmic.com:65000~ritpz06001.rithmic.com:65000~ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz06001.rithmic.com:56000~ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000~ritpz24050.rithmic.com:56000~ritpz24050.rithmic.net:56000~ritpz24050.theomne.net:56000~ritpz24050.theomne.com:56000~ritpz23010.rithmic.com:56000~ritpz23010.rithmic.net:56000~ritpz23010.theomne.net:56000~ritpz23010.theomne.com:56000~ritpz23011.rithmic.com:56000~ritpz23011.rithmic.net:56000~ritpz23011.theomne.net:56000~ritpz23011.theomne.com:56000~ritpz24013.rithmic.com:56000~ritpz24013.rithmic.net:56000~ritpz24013.theomne.net:56000~ritpz24013.theomne.com:56000",
		LocationBrokerAddress = "ritpz06001.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_tfy_singaporec",
		MarketConnectionPoint = "login_agent_tp_tfy_singaporec",
		PnLConnectionPoint = "login_agent_pnl_tfy_singaporec",
		HistoryConnectionPoint = "login_agent_history_tfy_singaporec",
		IndicatorConnectionPoint = "login_agent_indicator_tfyc",
		RepositoryConnectionPoint = "login_agent_repository_tfy_singaporec"
	};

	public static RithmicConnectionRoute Rithmic_TRADEIFY_SYDNEY { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_aws_au_domain",
		DomainServerAddress = "ritpz01000.01.rithmic.com:65000~ritpz20001.rithmic.com:65000~ritpz01004.01.rithmic.com:65000~ritpz04063.04.rithmic.com:65000~ritpz01004.01.rithmic.net:65000~ritpz04063.04.rithmic.net:65000~ritpz01004.01.theomne.net:65000~ritpz04063.04.theomne.net:65000~ritpz01004.01.theomne.com:65000~ritpz04063.04.theomne.com:65000",
		LicenseServerAddress = "ritpz20001.rithmic.com:56000~ritpz04063.04.rithmic.com:56000~ritpz01004.01.rithmic.com:56000~ritpz04063.04.rithmic.net:56000~ritpz04063.04.theomne.net:56000~ritpz04063.04.theomne.com:56000~ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000~ritpz24050.rithmic.com:56000~ritpz24050.rithmic.net:56000~ritpz24050.theomne.net:56000~ritpz24050.theomne.com:56000~ritpz23010.rithmic.com:56000~ritpz23010.rithmic.net:56000~ritpz23010.theomne.net:56000~ritpz23010.theomne.com:56000~ritpz23011.rithmic.com:56000~ritpz23011.rithmic.net:56000~ritpz23011.theomne.net:56000~ritpz23011.theomne.com:56000~ritpz24013.rithmic.com:56000~ritpz24013.rithmic.net:56000~ritpz24013.theomne.net:56000~ritpz24013.theomne.com:56000",
		LocationBrokerAddress = "ritpz20001.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_tfy_sydneyc",
		MarketConnectionPoint = "login_agent_tp_tfy_sydneyc",
		PnLConnectionPoint = "login_agent_pnl_tfy_sydneyc",
		HistoryConnectionPoint = "login_agent_history_tfy_sydneyc",
		IndicatorConnectionPoint = "login_agent_indicator_tfyc",
		RepositoryConnectionPoint = "login_agent_repository_tfy_sydneyc"
	};

	public static RithmicConnectionRoute Rithmic_TRADEIFY_TOKYO { get; } = new RithmicConnectionRoute
	{
		Domain = "rithmic_prod_aws_jp_domain",
		DomainServerAddress = "ritpz01000.01.rithmic.com:65000~ritpz15001.rithmic.com:65000~ritpz01001.01.rithmic.com:65000~ritpz01000.01.rithmic.com:65000~ritpz01001.01.rithmic.net:65000~ritpz01000.01.rithmic.net:65000~ritpz01001.01.theomne.net:65000~ritpz01000.01.theomne.net:65000~ritpz01001.01.theomne.com:65000~ritpz01000.01.theomne.com:65000",
		LicenseServerAddress = "ritpz15001.rithmic.com:56000~ritpz01000.01.rithmic.com:56000~ritpz01001.01.rithmic.com:56000~ritpz01000.01.rithmic.net:56000~ritpz01001.01.rithmic.net:56000~ritpz01000.01.theomne.net:56000~ritpz01001.01.theomne.net:56000~ritpz01000.01.theomne.com:56000~ritpz01001.01.theomne.com:56000~ritpz24050.rithmic.com:56000~ritpz24050.rithmic.net:56000~ritpz24050.theomne.net:56000~ritpz24050.theomne.com:56000~ritpz23010.rithmic.com:56000~ritpz23010.rithmic.net:56000~ritpz23010.theomne.net:56000~ritpz23010.theomne.com:56000~ritpz23011.rithmic.com:56000~ritpz23011.rithmic.net:56000~ritpz23011.theomne.net:56000~ritpz23011.theomne.com:56000~ritpz24013.rithmic.com:56000~ritpz24013.rithmic.net:56000~ritpz24013.theomne.net:56000~ritpz24013.theomne.net:56000",
		LocationBrokerAddress = "ritpz15001.rithmic.com:64100",
		LoggerAddress = "ritpz01000.01.rithmic.com:45454~ritpz01000.01.rithmic.net:45454~ritpz01000.01.theomne.net:45454~ritpz01000.01.theomne.com:45454",
		LogType = "log_net",
		AdminDomain = "dd_admin_sslc",
		OrdersConnectionPoint = "login_agent_op_tfy_tokyoc",
		MarketConnectionPoint = "login_agent_tp_tfy_tokyoc",
		PnLConnectionPoint = "login_agent_pnl_tfy_tokyoc",
		HistoryConnectionPoint = "login_agent_history_tfy_tokyoc",
		IndicatorConnectionPoint = "login_agent_indicator_tfyc",
		RepositoryConnectionPoint = "login_agent_repository_tfy_tokyoc"
	};

	public static RithmicConnectionRoute GenerateConnectionData(RithmicSystem system, RithmicGateway gateway)
	{
		if (system == RithmicSystem.RITHMIC_01 && gateway == RithmicGateway.AURORA_AREA)
		{
			return Rithmic_01_AURORA;
		}
		if (system == RithmicSystem.RITHMIC_01 && gateway == RithmicGateway.CHICAGO_AREA)
		{
			return Rithmic_01_CHICAGO;
		}
		if (system == RithmicSystem.RITHMIC_01 && gateway == RithmicGateway.COLO_75)
		{
			return Rithmic_01_COLO75;
		}
		if (system == RithmicSystem.RITHMIC_01 && gateway == RithmicGateway.EUROPE)
		{
			return Rithmic_01_EUROPE;
		}
		if (system == RithmicSystem.RITHMIC_01 && gateway == RithmicGateway.FRANKFURT)
		{
			return Rithmic_01_FRANKFURT;
		}
		if (system == RithmicSystem.RITHMIC_01 && gateway == RithmicGateway.SINGAPORE)
		{
			return Rithmic_01_SINGAPORE;
		}
		if (system == RithmicSystem.RITHMIC_01 && gateway == RithmicGateway.TOKYO1)
		{
			return Rithmic_01_TOKYO;
		}
		if (system == RithmicSystem.RITHMIC_01 && gateway == RithmicGateway.HONG_KONG)
		{
			return Rithmic_01_HONGKONG;
		}
		if (system == RithmicSystem.RITHMIC_01 && gateway == RithmicGateway.SYDNEY)
		{
			return Rithmic_01_SYDNEY;
		}
		if (system == RithmicSystem.RITHMIC_01 && gateway == RithmicGateway.US_EAST)
		{
			return Rithmic_01_US_EAST;
		}
		if (system == RithmicSystem.RITHMIC_01 && gateway == RithmicGateway.US_WEST)
		{
			return Rithmic_01_US_WEST;
		}
		if (system == RithmicSystem.RITHMIC_01 && gateway == RithmicGateway.MDP3)
		{
			return Rithmic_01_MDP3;
		}
		if (system == RithmicSystem.RITHMIC_01 && gateway == RithmicGateway.SAO_PAOLO)
		{
			return Rithmic_01_SAOPAOLO;
		}
		if (system == RithmicSystem.RITHMIC_PAPER_TRADING && gateway == RithmicGateway.CHICAGO_AREA)
		{
			return Rithmic_PAPER_CHICAGO;
		}
		if (system == RithmicSystem.RITHMIC_PAPER_TRADING && gateway == RithmicGateway.EUROPE)
		{
			return Rithmic_PAPER_EUROPE;
		}
		if (system == RithmicSystem.RITHMIC_PAPER_TRADING && gateway == RithmicGateway.FRANKFURT)
		{
			return Rithmic_PAPER_FRANKFURT;
		}
		if (system == RithmicSystem.RITHMIC_PAPER_TRADING && gateway == RithmicGateway.SATELLITE_LINK)
		{
			return Rithmic_PAPER_SATELITE_LINK;
		}
		if (system == RithmicSystem.RITHMIC_PAPER_TRADING && gateway == RithmicGateway.COLO_75)
		{
			return Rithmic_PAPER_COLO75;
		}
		if (system == RithmicSystem.RITHMIC_PAPER_TRADING && gateway == RithmicGateway.SINGAPORE)
		{
			return Rithmic_PAPER_SINGAPORE;
		}
		if (system == RithmicSystem.RITHMIC_PAPER_TRADING && gateway == RithmicGateway.TOKYO1)
		{
			return Rithmic_PAPER_TOKYO1;
		}
		if (system == RithmicSystem.RITHMIC_PAPER_TRADING && gateway == RithmicGateway.TOKYO2)
		{
			return Rithmic_PAPER_TOKYO2;
		}
		if (system == RithmicSystem.RITHMIC_PAPER_TRADING && gateway == RithmicGateway.HONG_KONG)
		{
			return Rithmic_PAPER_HONGKONG;
		}
		if (system == RithmicSystem.RITHMIC_PAPER_TRADING && gateway == RithmicGateway.SYDNEY)
		{
			return Rithmic_PAPER_SYDNEY;
		}
		if (system == RithmicSystem.RITHMIC_PAPER_TRADING && gateway == RithmicGateway.SAO_PAOLO)
		{
			return Rithmic_PAPER_SAO_PAOLO;
		}
		if (system == RithmicSystem.RITHMIC_04_COLO && gateway == RithmicGateway.AURORA)
		{
			return Rithmic_04_COLO_AURORA;
		}
		if (system == RithmicSystem.RITHMIC_04_COLO && gateway == RithmicGateway.AURORA_AREA)
		{
			return Rithmic_04_COLO_AURORA_AREA;
		}
		if (system == RithmicSystem.RITHMIC_04_COLO && gateway == RithmicGateway.COLO_75)
		{
			return Rithmic_04_COLO_COLO_75;
		}
		if (system == RithmicSystem.RITHMIC_TEST && gateway == RithmicGateway.ORANGEBURG)
		{
			return Rithmic_TEST_ORANGEBURG;
		}
		if (system == RithmicSystem.TOPSTEP_TRADER && gateway == RithmicGateway.CHICAGO_AREA)
		{
			return Rithmic_TOPSTEP_CHICAGO;
		}
		if (system == RithmicSystem.TOPSTEP_TRADER && gateway == RithmicGateway.EUROPE)
		{
			return Rithmic_TOPSTEP_EUROPE;
		}
		if (system == RithmicSystem.TOPSTEP_TRADER && gateway == RithmicGateway.FRANKFURT)
		{
			return Rithmic_TOPSTEP_FRANKFURT;
		}
		if (system == RithmicSystem.TOPSTEP_TRADER && gateway == RithmicGateway.SINGAPORE)
		{
			return Rithmic_TOPSTEP_SINGAPORE;
		}
		if (system == RithmicSystem.TOPSTEP_TRADER && gateway == RithmicGateway.TOKYO1)
		{
			return Rithmic_TOPSTEP_TOKYO;
		}
		if (system == RithmicSystem.TOPSTEP_TRADER && gateway == RithmicGateway.HONG_KONG)
		{
			return Rithmic_TOPSTEP_HONG_KONG;
		}
		if (system == RithmicSystem.TOPSTEP_TRADER && gateway == RithmicGateway.SYDNEY)
		{
			return Rithmic_TOPSTEP_SYDNEY;
		}
		if (system == RithmicSystem.TOPSTEP_TRADER && gateway == RithmicGateway.SAO_PAOLO)
		{
			return Rithmic_TOPSTEP_SAO_PAOLO;
		}
		if (system == RithmicSystem.MES_CAPITAL && gateway == RithmicGateway.CHICAGO_AREA)
		{
			return Rithmic_MES_CHICAGO;
		}
		if (system == RithmicSystem.MES_CAPITAL && gateway == RithmicGateway.SINGAPORE)
		{
			return Rithmic_MES_SINGAPORE;
		}
		if (system == RithmicSystem.MES_CAPITAL && gateway == RithmicGateway.TOKYO1)
		{
			return Rithmic_MES_TOKYO;
		}
		if (system == RithmicSystem.T3_TRADING && gateway == RithmicGateway.AURORA)
		{
			return Rithmic_T3_AURORA;
		}
		if (system == RithmicSystem.T3_TRADING && gateway == RithmicGateway.SECAUCUS)
		{
			return Rithmic_T3_SECAUCUS;
		}
		if (system == RithmicSystem.SPEED_UP && gateway == RithmicGateway.CHICAGO_AREA)
		{
			return Rithmic_SPEEDUP_CHICAGO;
		}
		if (system == RithmicSystem.TRADEIFY && gateway == RithmicGateway.CHICAGO_AREA)
		{
			return Rithmic_TRADEIFY_CHICAGO;
		}
		if (system == RithmicSystem.TRADEIFY && gateway == RithmicGateway.COLO_75)
		{
			return Rithmic_TRADEIFY_COLO75;
		}
		if (system == RithmicSystem.TRADEIFY && gateway == RithmicGateway.EUROPE)
		{
			return Rithmic_TRADEIFY_EUROPE;
		}
		if (system == RithmicSystem.TRADEIFY && gateway == RithmicGateway.FRANKFURT)
		{
			return Rithmic_TRADEIFY_FRANKFURT;
		}
		if (system == RithmicSystem.TRADEIFY && gateway == RithmicGateway.HONG_KONG)
		{
			return Rithmic_TRADEIFY_HONG_KONG;
		}
		if (system == RithmicSystem.TRADEIFY && gateway == RithmicGateway.SAO_PAOLO)
		{
			return Rithmic_TRADEIFY_SAO_PAOLO;
		}
		if (system == RithmicSystem.TRADEIFY && gateway == RithmicGateway.SINGAPORE)
		{
			return Rithmic_TRADEIFY_SINGAPORE;
		}
		if (system == RithmicSystem.TRADEIFY && gateway == RithmicGateway.SYDNEY)
		{
			return Rithmic_TRADEIFY_SYDNEY;
		}
		if (system == RithmicSystem.TRADEIFY && gateway == RithmicGateway.TOKYO1)
		{
			return Rithmic_TRADEIFY_TOKYO;
		}
		throw new InvalidOperationException($"Unsupported System/Gateway combination: System={system}, Gateway={gateway}.");
	}
}
